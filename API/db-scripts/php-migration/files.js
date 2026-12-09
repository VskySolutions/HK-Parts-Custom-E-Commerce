#!/usr/bin/env node
// PHP storage files -> .NET storage.
//
//   node files.js manifest --storage <PHP storage dir> --server localhost --database HKParts_Migration [--user u --password p]
//       Lists every file under the PHP storage folder into php_archive._files (folder, name, size, mime).
//       Run before the module scripts: they only create Media / document rows for files that exist.
//
//   node files.js copy --storage <PHP storage dir> --uploads <API wwwroot/uploads> --private <API App_Data/private>
//                      --server ... --database ...
//       Copies every public folder to <uploads>/php/<folder>/ (all files, referenced or not, so nothing is
//       lost) and each customer document to <private>/<StorageKey> as recorded by M05. Existing files with
//       the same size are skipped, so re-running is cheap. Customer document files with no PHP row go to
//       <private>/php-unreferenced/customer_documents/, and storage/data import CSVs to <private>/php-data/.
//
// Needs sqlcmd and bcp on PATH.
'use strict'
const fs = require('fs')
const path = require('path')
const { spawnSync } = require('child_process')

const cmd = process.argv[2]
const args = {}
for (let i = 3; i < process.argv.length; i += 2) args[process.argv[i].replace(/^--/, '')] = process.argv[i + 1]
if (!['manifest', 'copy'].includes(cmd) || !args.storage || !args.server || !args.database) {
  console.error('usage: node files.js manifest|copy --storage <dir> --server <host> --database <db> [--uploads dir --private dir] [--user u --password p]')
  process.exit(2)
}
const auth = args.user ? ['-U', args.user, '-P', args.password] : ['-E']
const bcpAuth = args.user ? ['-U', args.user, '-P', args.password] : ['-T']
const WORK = path.join(__dirname, 'work')
fs.mkdirSync(WORK, { recursive: true })

const PRIVATE_FOLDERS = new Set(['customer_documents', 'data']) // never published under wwwroot
const MIME = {
  '.jpg': 'image/jpeg', '.jpeg': 'image/jpeg', '.png': 'image/png', '.gif': 'image/gif', '.webp': 'image/webp',
  '.svg': 'image/svg+xml', '.bmp': 'image/bmp', '.pdf': 'application/pdf', '.csv': 'text/csv', '.txt': 'text/plain',
  '.doc': 'application/msword', '.docx': 'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
  '.xls': 'application/vnd.ms-excel', '.xlsx': 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
  '.mp4': 'video/mp4', '.heic': 'image/heic', '.json': 'application/json'
}
const mimeOf = (f) => MIME[path.extname(f).toLowerCase()] || 'application/octet-stream'

function walk (dir, rel = '', out = []) {
  for (const e of fs.readdirSync(dir, { withFileTypes: true })) {
    const r = rel ? rel + '/' + e.name : e.name
    if (e.isDirectory()) walk(path.join(dir, e.name), r, out)
    else out.push(r)
  }
  return out
}

function sqlcmd (sql, label) {
  const f = path.join(WORK, `_files_${label}.sql`)
  fs.writeFileSync(f, sql)
  const r = spawnSync('sqlcmd', ['-S', args.server, ...auth, '-d', args.database, '-b', '-I', '-f', '65001', '-W', '-h', '-1', '-s', '\t', '-i', f], { encoding: 'utf8', maxBuffer: 1 << 26 })
  if (r.status !== 0) throw new Error(`sqlcmd failed (${label}):\n${r.stdout}\n${r.stderr}`)
  return r.stdout
}

function manifest () {
  const root = path.resolve(args.storage)
  const files = walk(root).filter((r) => r.includes('/')) // top-level files (e.g. images.json) are not attachments
  const rows = files.map((r) => {
    const i = r.indexOf('/')
    const st = fs.statSync(path.join(root, r))
    return [r.slice(0, i), r.slice(i + 1), String(st.size), mimeOf(r), PRIVATE_FOLDERS.has(r.slice(0, i)) ? '1' : '0']
  })
  const dat = path.join(WORK, '_files.dat')
  fs.writeFileSync(dat, Buffer.from(rows.map((r) => r.join('~|~') + '~#~').join(''), 'utf16le'))
  sqlcmd(`IF OBJECT_ID(N'php_archive._files') IS NOT NULL DROP TABLE php_archive._files;
CREATE TABLE php_archive._files (folder nvarchar(100) NOT NULL, name nvarchar(400) NOT NULL, size_bytes bigint NOT NULL,
  mime nvarchar(200) NOT NULL, is_private bit NOT NULL, CONSTRAINT PK_php_files PRIMARY KEY (folder, name));`, 'ddl')
  const r = spawnSync('bcp', [`${args.database}.php_archive._files`, 'in', dat, '-S', args.server, ...bcpAuth, '-w', '-t', '~|~', '-r', '~#~'], { encoding: 'utf8' })
  if (r.status !== 0 || !/(\d+) rows copied/.test(r.stdout)) throw new Error('bcp failed: ' + r.stdout + r.stderr)
  fs.unlinkSync(dat)
  const byFolder = {}
  for (const x of rows) byFolder[x[0]] = (byFolder[x[0]] || 0) + 1
  console.log(`Manifest: ${rows.length} files from ${root}`)
  for (const [k, v] of Object.entries(byFolder)) console.log(`  ${k.padEnd(24)} ${v}`)
}

function copyFile (src, dst) {
  if (fs.existsSync(dst) && fs.statSync(dst).size === fs.statSync(src).size) return false
  fs.mkdirSync(path.dirname(dst), { recursive: true })
  fs.copyFileSync(src, dst)
  return true
}

function copy () {
  if (!args.uploads || !args.private) throw new Error('copy needs --uploads and --private')
  const root = path.resolve(args.storage)
  let copied = 0; let skipped = 0; let missing = 0
  // 1. Public folders: everything, under uploads/php/<folder>/<name>.
  for (const rel of walk(root).filter((r) => r.includes('/'))) {
    const folder = rel.slice(0, rel.indexOf('/'))
    if (PRIVATE_FOLDERS.has(folder)) continue
    copyFile(path.join(root, rel), path.join(args.uploads, 'php', ...rel.split('/'))) ? copied++ : skipped++
  }
  // 2. Customer documents: to the StorageKey M05 recorded (customer-documents/<new customer id>/<file>).
  const out = sqlcmd(`SET NOCOUNT ON; SELECT php_source, StorageKey FROM php_archive._map_customer_document;`, 'docs')
  const docRows = out.split(/\r?\n/).filter((l) => l.includes('\t')).map((l) => l.split('\t'))
  for (const [src, key] of docRows) {
    const from = path.join(root, ...src.split('/'))
    if (!fs.existsSync(from)) { missing++; console.log('  missing customer document: ' + src); continue }
    copyFile(from, path.join(args.private, ...key.split('/'))) ? copied++ : skipped++
  }
  // 2b. Customer document files with no PHP row (old/test uploads): kept privately, not linked to anyone.
  const mapped = new Set(docRows.map((r) => r[0]))
  const docs = path.join(root, 'customer_documents')
  if (fs.existsSync(docs)) {
    for (const rel of walk(docs)) {
      if (mapped.has('customer_documents/' + rel)) continue
      copyFile(path.join(docs, rel), path.join(args.private, 'php-unreferenced', 'customer_documents', ...rel.split('/'))) ? copied++ : skipped++
    }
  }
  // 3. Import files (storage/data) go next to the private documents for reference.
  const data = path.join(root, 'data')
  if (fs.existsSync(data)) for (const rel of walk(data)) copyFile(path.join(data, rel), path.join(args.private, 'php-data', ...rel.split('/'))) ? copied++ : skipped++
  console.log(`Copied ${copied} files, ${skipped} already up to date, ${missing} customer documents missing.`)
  process.exit(missing ? 1 : 0)
}

try { cmd === 'manifest' ? manifest() : copy() } catch (e) { console.error(e.message || e); process.exit(1) }
