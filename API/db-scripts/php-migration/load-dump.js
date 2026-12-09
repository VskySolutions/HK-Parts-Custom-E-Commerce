#!/usr/bin/env node
// Loads a mysqldump of the live PHP database, unchanged, into the [php_archive] schema of a SQL Server
// database. Every table, row and column is copied; the module scripts (M01..M10) then read from there.
//
//   node load-dump.js --dump <file.sql> --server localhost --database HKParts_Migration
//                     [--user sa --password ***]   (default: Windows authentication)
//                     [--work <dir>]               (temp data files; default ./work)
//                     [--only table1,table2]       (reload just these tables)
//
// Needs: Node 18+, sqlcmd and bcp on PATH. Re-running drops and reloads the php_archive tables.
// Type mapping keeps MySQL values: zero dates ('0000-00-00') become NULL (counted in the report),
// '' and NULL stay distinct, unsigned ints widen, TIME is kept as text (MySQL allows > 24h).
'use strict'
const fs = require('fs')
const path = require('path')
const readline = require('readline')
const { spawnSync } = require('child_process')

const args = {}
for (let i = 2; i < process.argv.length; i += 2) args[process.argv[i].replace(/^--/, '')] = process.argv[i + 1]
if (!args.dump || !args.server || !args.database) {
  console.error('usage: node load-dump.js --dump <file.sql> --server <host> --database <db> [--user u --password p] [--work dir] [--only t1,t2]')
  process.exit(2)
}
// An unzipped .sql.gz can land as a folder of the same name holding the .sql: use the one .sql inside.
if (fs.existsSync(args.dump) && fs.statSync(args.dump).isDirectory()) {
  const inner = fs.readdirSync(args.dump).filter((f) => f.toLowerCase().endsWith('.sql'))
  if (inner.length !== 1) { console.error(`--dump is a folder with ${inner.length} .sql files; give the file itself.`); process.exit(2) }
  args.dump = path.join(args.dump, inner[0])
}
const WORK = path.resolve(args.work || path.join(__dirname, 'work'))
const ONLY = args.only ? new Set(args.only.split(',')) : null
fs.mkdirSync(WORK, { recursive: true })

const FT = '~|~' // field terminator
const RT = '~#~' // row terminator (no newline: bcp turns \n into \r\n)
const auth = args.user ? ['-U', args.user, '-P', args.password] : ['-E']
const bcpAuth = args.user ? ['-U', args.user, '-P', args.password] : ['-T']

// ---------- MySQL -> SQL Server types ----------
function mapType (def) {
  const m = def.match(/^([a-z]+)(?:\(([^)]*)\))?( unsigned)?/)
  const [, t, size, unsigned] = m
  switch (t) {
    case 'tinyint': return 'smallint'
    case 'smallint': return unsigned ? 'int' : 'smallint'
    case 'mediumint': return 'int'
    case 'int': return unsigned ? 'bigint' : 'int'
    case 'bigint': return unsigned ? 'decimal(20,0)' : 'bigint'
    case 'decimal': return `decimal(${size || '10,0'})`
    case 'float': case 'double': return 'float'
    case 'char': case 'varchar': return Number(size) > 4000 ? 'nvarchar(max)' : `nvarchar(${size})`
    case 'tinytext': case 'text': case 'mediumtext': case 'longtext': case 'json': return 'nvarchar(max)'
    case 'enum': case 'set': return 'nvarchar(255)'
    case 'timestamp': case 'datetime': return 'datetime2(0)'
    case 'date': return 'date'
    case 'time': return 'nvarchar(10)'
    case 'year': return 'smallint'
    case 'blob': case 'tinyblob': case 'mediumblob': case 'longblob': case 'binary': case 'varbinary':
      return 'nvarchar(max)' // none in the live dump; kept as text if they appear
    default: throw new Error('Unmapped MySQL type: ' + def)
  }
}
const isDate = (sqlType) => sqlType.startsWith('datetime') || sqlType === 'date'

// ---------- dump parsing ----------
const ESC = { n: '\n', r: '\r', t: '\t', 0: '\0', Z: '\x1a', b: '\b' }
function parseTuples (s, start, onRow) {
  let i = start
  const n = s.length
  while (i < n) {
    while (i < n && s[i] !== '(') i++
    if (i >= n) break
    i++
    const vals = []
    let v = ''
    let inStr = false
    let quoted = false
    for (; i < n; i++) {
      const c = s[i]
      if (inStr) {
        if (c === '\\') { const e = s[++i]; v += ESC[e] !== undefined ? ESC[e] : e } else if (c === "'") inStr = false
        else v += c
      } else if (c === "'") { inStr = true; quoted = true } else if (c === ',' || c === ')') {
        vals.push(quoted ? v : (v === 'NULL' ? null : v))
        v = ''
        quoted = false
        if (c === ')') { i++; break }
      } else v += c
    }
    onRow(vals)
  }
}

const tables = new Map() // name -> { cols:[{name,mysql,sql}], pk:[], rows, zeroDates, out }
let cur = null

function openOut (t) {
  t.file = path.join(WORK, t.name + '.dat')
  t.out = fs.openSync(t.file, 'w')
  t.buf = []
  t.bufLen = 0
}
function flush (t) {
  if (!t.buf.length) return
  fs.writeSync(t.out, Buffer.from(t.buf.join(''), 'utf16le'))
  t.buf = []
  t.bufLen = 0
}
function encode (t, vals) {
  if (vals.length !== t.cols.length) throw new Error(`${t.name}: row has ${vals.length} values, table has ${t.cols.length} columns`)
  const parts = vals.map((v, k) => {
    if (v === null) return ''
    if (isDate(t.cols[k].sql) && (v.startsWith('0000-00-00') || v.startsWith('-'))) { t.zeroDates++; return '' }
    if (v === '') return '\u0000' // bcp: a lone NUL = empty string, empty field = NULL
    if (v.includes(FT) || v.includes(RT)) throw new Error(`${t.name}: value contains a bcp terminator`)
    return v
  })
  return parts.join(FT) + RT
}

async function parseDump () {
  const rl = readline.createInterface({ input: fs.createReadStream(args.dump, { encoding: 'utf8', highWaterMark: 1 << 22 }), crlfDelay: Infinity })
  for await (const line of rl) {
    if (line.startsWith('CREATE TABLE `')) {
      const name = line.slice(14, line.indexOf('`', 14))
      cur = { name, cols: [], pk: [], rows: 0, zeroDates: 0, skip: ONLY && !ONLY.has(name) }
      tables.set(name, cur)
      if (!cur.skip) openOut(cur)
      continue
    }
    if (cur && line.startsWith('  `')) {
      const m = line.match(/^ {2}`([^`]+)` (.+?)(,)?$/)
      cur.cols.push({ name: m[1], mysql: m[2], sql: mapType(m[2]) })
      continue
    }
    if (cur && line.startsWith('  PRIMARY KEY (')) {
      cur.pk = [...line.matchAll(/`([^`]+)`/g)].map((x) => x[1])
      continue
    }
    if (line.startsWith(')')) { cur = null; continue }
    if (line.startsWith('INSERT INTO `')) {
      const t = tables.get(line.slice(13, line.indexOf('`', 13)))
      if (t.skip) continue
      parseTuples(line, line.indexOf(' VALUES ') + 8, (vals) => {
        t.rows++
        const s = encode(t, vals)
        t.buf.push(s)
        t.bufLen += s.length
        if (t.bufLen > 4e6) flush(t)
      })
    }
  }
  for (const t of tables.values()) if (!t.skip) { flush(t); fs.closeSync(t.out) }
}

// ---------- SQL Server side ----------
function sqlcmd (sql, label) {
  const f = path.join(WORK, `_${label}.sql`)
  fs.writeFileSync(f, sql)
  const r = spawnSync('sqlcmd', ['-S', args.server, ...auth, '-d', args.database, '-b', '-I', '-f', '65001', '-i', f], { encoding: 'utf8' })
  if (r.status !== 0) throw new Error(`sqlcmd failed (${label}):\n${r.stdout}\n${r.stderr}`)
  return r.stdout
}
const q = (n) => '[' + n.replace(/]/g, ']]') + ']'

function ddl (t) {
  const cols = t.cols.map((c) => `  ${q(c.name)} ${c.sql} ${t.pk.includes(c.name) ? "NOT NULL" : "NULL"}`)
  if (t.pk.length) cols.push(`  CONSTRAINT ${q('PK_php_' + t.name)} PRIMARY KEY (${t.pk.map(q).join(', ')})`)
  return `IF OBJECT_ID(N'php_archive.${t.name}') IS NOT NULL DROP TABLE php_archive.${q(t.name)};\nCREATE TABLE php_archive.${q(t.name)} (\n${cols.join(',\n')}\n);\n`
}

function bcp (t) {
  const r = spawnSync('bcp', [`${args.database}.php_archive.${t.name}`, 'in', t.file, '-S', args.server, ...bcpAuth,
    '-w', '-t', FT, '-r', RT, '-k', '-b', '50000', '-h', 'TABLOCK', '-e', path.join(WORK, t.name + '.err')], { encoding: 'utf8', maxBuffer: 1 << 26 })
  const m = (r.stdout || '').match(/(\d+) rows copied/)
  if (r.status !== 0 || !m) throw new Error(`bcp failed for ${t.name}:\n${r.stdout}\n${r.stderr}`)
  return Number(m[1])
}

async function main () {
  const t0 = Date.now()
  console.log(`Parsing ${args.dump} ...`)
  await parseDump()
  const list = [...tables.values()].filter((t) => !t.skip)
  console.log(`Parsed ${list.length} tables, ${list.reduce((a, t) => a + t.rows, 0).toLocaleString("en-US")} rows in ${((Date.now() - t0) / 1000).toFixed(0)}s`)

  sqlcmd(`IF SCHEMA_ID(N'php_archive') IS NULL EXEC(N'CREATE SCHEMA php_archive');
IF OBJECT_ID(N'php_archive._load_report') IS NULL
  CREATE TABLE php_archive._load_report (table_name sysname NOT NULL PRIMARY KEY, dump_rows int NOT NULL,
    loaded_rows int NOT NULL, zero_dates_nulled int NOT NULL, dump_file nvarchar(400) NOT NULL, loaded_on_utc datetime2(0) NOT NULL);
${list.map(ddl).join('\n')}`, 'ddl')

  const report = []
  for (const t of list) {
    const n = t.rows ? bcp(t) : 0
    report.push({ t, n })
    console.log(`  ${t.name.padEnd(45)} ${String(t.rows).padStart(10)} dump  ${String(n).padStart(10)} loaded${t.zeroDates ? `  (${t.zeroDates} zero dates -> NULL)` : ''}${n !== t.rows ? '   <-- MISMATCH' : ''}`)
    fs.unlinkSync(t.file)
    const err = path.join(WORK, t.name + '.err')
    if (fs.existsSync(err) && fs.statSync(err).size === 0) fs.unlinkSync(err)
  }

  const esc = (s) => s.replace(/'/g, "''")
  sqlcmd(report.map(({ t, n }) => `MERGE php_archive._load_report AS d USING (SELECT N'${t.name}' AS table_name) AS s ON d.table_name = s.table_name
WHEN MATCHED THEN UPDATE SET dump_rows = ${t.rows}, loaded_rows = ${n}, zero_dates_nulled = ${t.zeroDates}, dump_file = N'${esc(path.basename(args.dump))}', loaded_on_utc = SYSUTCDATETIME()
WHEN NOT MATCHED THEN INSERT VALUES (N'${t.name}', ${t.rows}, ${n}, ${t.zeroDates}, N'${esc(path.basename(args.dump))}', SYSUTCDATETIME());`).join('\n'), 'report')

  const bad = report.filter(({ t, n }) => n !== t.rows)
  console.log(`\n${list.length} tables loaded into ${args.database}.php_archive in ${((Date.now() - t0) / 1000).toFixed(0)}s; ${bad.length ? bad.length + ' MISMATCHES' : 'all row counts match'}.`)
  process.exit(bad.length ? 1 : 0)
}
main().catch((e) => { console.error(e.message || e); process.exit(1) })
