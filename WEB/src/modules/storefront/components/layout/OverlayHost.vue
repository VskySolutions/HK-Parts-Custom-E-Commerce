<template>
  <div class="edz-overlays">
    <template v-for="item in items" :key="item.overlay.id">
      <component :is="'style'" v-if="item.css">{{ item.css }}</component>
      <transition name="edz-ov-fade">
        <div
          v-show="item.visible"
          :id="'edz-ov-' + item.overlay.id"
          class="edz-ov-mask"
          :class="[maskClass(item), item.overlay.cssClass]"
          @click="onMaskClick(item, $event)"
        >
          <div class="edz-ov-body" :style="bodyStyle(item.overlay)">
            <!-- top-banner / banner -->
            <div v-if="item.overlay.template === 'banner'" class="top banner">
              <div class="text-right">
                <a v-if="item.overlay.closeShow" class="edz-ov-close" @click="close(item)">{{ item.overlay.closeLinkText || 'close x' }}<q-tooltip>Close</q-tooltip></a>
              </div>
              <CmsHtml :html="item.overlay.body" />
            </div>

            <!-- newsletter / newsletter-corner, emailz-direct-newsletter -->
            <div v-else-if="isNewsletter(item)" class="promo-hold">
              <a v-if="item.overlay.closeShow" class="edz-ov-close edz-ov-close2" @click="close(item)">{{ item.overlay.closeLinkText || 'close x' }}</a>
              <div class="signup">
                <CmsHtml :html="item.overlay.body" />
                <div v-if="item.done" class="edz-ov-msg">Thank you for subscribing!</div>
                <form v-else @submit.prevent="subscribe(item)">
                  <div v-if="item.error" class="edz-ov-msg">*{{ item.error }}</div>
                  <div class="field-hold">
                    <input v-model.trim="item.email" type="email" class="email" placeholder="Enter Email" required maxlength="256" aria-label="Email address">
                    <button class="btn" type="submit" :disabled="item.busy">Subscribe</button>
                  </div>
                </form>
              </div>
            </div>

            <!-- age-verify / age-verify -->
            <div v-else-if="item.overlay.template === 'age-verify'" class="promo-hold">
              <img v-if="item.overlay.mainImageUrl" class="promo-img" :src="$media(item.overlay.mainImageUrl)" :alt="item.overlay.name">
              <CmsHtml :html="item.overlay.body" />
              <div class="verify-btns text-center">
                <a class="btn edz-ov-btn-primary" @click="convertAndClose(item)">I am over {{ minAge(item) }}</a>
                &nbsp;&nbsp;
                <a class="btn" @click="go(item.overlay.url || '/')">I am under {{ minAge(item) }}</a>
              </div>
            </div>

            <!-- age-verify / age-check -->
            <div v-else-if="item.overlay.template === 'age-check'" class="signup">
              <CmsHtml :html="item.overlay.body" />
              <form @submit.prevent="checkAge(item)">
                <div v-if="item.error" class="edz-ov-msg text-center">**{{ item.error }}**</div>
                <div class="edz-ov-dob">
                  <label>Month
                    <select v-model="item.dob.month" required>
                      <option value="">Select Month</option>
                      <option v-for="(m, i) in months" :key="m" :value="i + 1">{{ String(i + 1).padStart(2, '0') }} - {{ m }}</option>
                    </select>
                  </label>
                  <label>Day
                    <select v-model="item.dob.day" required>
                      <option value="">Select Day</option>
                      <option v-for="d in 31" :key="d" :value="d">{{ String(d).padStart(2, '0') }}</option>
                    </select>
                  </label>
                  <label>Year
                    <select v-model="item.dob.year" required>
                      <option v-for="y in years" :key="y" :value="y">{{ y }}</option>
                    </select>
                  </label>
                </div>
                <div class="field-hold text-center"><button class="btn" type="submit">Enter Site</button></div>
              </form>
              <div v-if="item.overlay.closeShow" class="text-center">
                <a class="edz-ov-close" @click="close(item)">{{ item.overlay.closeLinkText || 'close x' }}</a>
              </div>
            </div>

            <!-- promotion / promotional-ad, promotional-corner-ad -->
            <div v-else-if="item.overlay.template === 'promotional-ad' || item.overlay.template === 'promotional-corner-ad'" class="promo-hold">
              <component :is="item.overlay.url ? 'a' : 'div'" :href="item.overlay.url ? siteUrl(item.overlay.url) : undefined" @click="item.overlay.url && promoClick(item, $event)">
                <CmsHtml v-if="item.overlay.body" :html="item.overlay.body" />
                <img v-if="item.overlay.mainImageUrl" class="promo-img" :src="$media(item.overlay.mainImageUrl)" :alt="item.overlay.name">
              </component>
              <template v-if="item.overlay.closeShow">
                <br>
                <a class="edz-ov-close text-center" @click="close(item)">{{ item.overlay.closeLinkText || 'No Thanks' }}</a>
              </template>
            </div>

            <!-- promotion / promotional-exit-survey -->
            <div v-else-if="item.overlay.template === 'promotional-exit-survey'" class="promo-hold">
              <img v-if="item.overlay.mainImageUrl" class="promo-img" :src="$media(item.overlay.mainImageUrl)" :alt="item.overlay.name">
              <CmsHtml v-if="item.overlay.body" :html="item.overlay.body" />
              <div v-if="item.done" class="edz-ov-msg text-center">Thank you for your feedback!</div>
              <form v-else class="edz-ov-survey" @submit.prevent="submitSurvey(item)">
                <div class="edz-ov-survey__reasons">
                  <label v-for="r in exitReasons" :key="r.value"><input v-model="item.reason" type="radio" :value="r.value"> {{ r.label }}</label>
                </div>
                <div class="edz-ov-survey__feedback">
                  <textarea v-model="item.feedback" placeholder="Leave us feedback!" maxlength="2000" />
                  <button type="submit" class="btn">Submit</button>
                </div>
              </form>
              <div v-if="item.overlay.closeShow" class="text-center">
                <a class="edz-ov-close" @click="close(item)">{{ item.overlay.closeLinkText || 'No Thanks' }}</a>
              </div>
            </div>

            <!-- custom / custom (also the fallback for unknown templates) -->
            <div v-else class="custom-hold">
              <a v-if="item.overlay.closeShow" class="edz-ov-close edz-close" @click="close(item)">
                <span v-if="item.overlay.closeLinkText">{{ item.overlay.closeLinkText }}&nbsp;&nbsp;</span>
                <q-icon name="o_close" size="22px" />
              </a>
              <template v-if="item.overlay.mainImageUrl">
                <a v-if="item.overlay.url" :href="siteUrl(item.overlay.url)" @click="promoClick(item, $event)">
                  <img class="promo-img" :src="$media(item.overlay.mainImageUrl)" :alt="item.overlay.name">
                </a>
                <img v-else class="promo-img" :src="$media(item.overlay.mainImageUrl)" :alt="item.overlay.name">
              </template>
              <CmsHtml v-if="item.overlay.body" :html="item.overlay.body" />
            </div>
          </div>
        </div>
      </transition>
    </template>
  </div>
</template>

<script setup>
/*
 * Layout → Overlay Manager on the storefront — a port of the PHP overlay-manager package
 * (resources/views/overlays/include, set-cookies, set-styles and the per-type templates).
 *
 * The server picks the campaigns for this page (active window, login, blacklist, global / page / flag
 * targeting); this host picks one random active overlay per campaign (PHP orderByRaw RAND()) and applies
 * the client rules exactly as PHP did:
 *  - cookie edz_ov_set{campaign} (lifetime = campaign cookie days) suppresses the campaign once closed /
 *    converted; edz_ov_pv{campaign} counts page views for the "pages" / "both" delays;
 *  - delay types none, seconds, pages, both, trigger (click), trigger_hover, scroll, inactivity,
 *    sequence / sequence_delay (?page= number), exit (mouse leaves the top / scroll back up on touch);
 *  - close link, close on mask click, desktop / mobile screens, top-banner shown at the top of the page;
 *  - view tracked when shown, conversion on signup / age confirmation / promo click / survey submit.
 * Every SPA navigation counts as a page load: campaigns are re-fetched and re-armed.
 */
import { ref, reactive, watch, nextTick, onBeforeUnmount } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { mediaUrl } from 'services/api'
import { newsletterApi } from 'modules/storefront/api'
import { layoutApi, siteUrl, isInternalUrl } from 'modules/storefront/layout-api'
import CmsHtml from './CmsHtml.vue'

const route = useRoute()
const router = useRouter()

const items = ref([])
let cleanups = []
let loadToken = 0

const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
const thisYear = new Date().getFullYear()
const years = Array.from({ length: 111 }, (_, i) => thisYear - i)
const exitReasons = [
  { value: "Can't find what they are looking for", label: "Can't find what you are looking for?" },
  { value: 'Prices not reasonable', label: 'Prices not reasonable?' },
  { value: 'Checkout process not easy', label: 'Checkout process not easy?' },
  { value: 'Out of stock', label: 'Out of stock?' },
  { value: "Don't trust us", label: 'Do you trust us?' },
  { value: 'Other', label: 'Other (tell us why in comments)' }
]

// ---- cookies (PHP edz_ov_setCookie / edz_ov_getCookie) ------------------------------------------
function setCookie (name, value, days) {
  const d = new Date()
  d.setTime(d.getTime() + (Number(days) || 0) * 24 * 60 * 60 * 1000)
  document.cookie = name + '=' + value + '; expires=' + d.toUTCString() + '; path=/; SameSite=Lax'
}
function getCookie (name) {
  const prefix = name + '='
  for (const part of document.cookie.split(';')) {
    const c = part.trim()
    if (c.startsWith(prefix)) return parseInt(c.substring(prefix.length), 10) || 0
  }
  return 0
}
const setKey = (item) => 'edz_ov_set' + item.campaign.id
const pvKey = (item) => 'edz_ov_pv' + item.campaign.id
const suppressed = (item) => getCookie(setKey(item)) > 0
const remember = (item) => setCookie(setKey(item), 1, item.campaign.cookieLifeDays)

// ---- styles (PHP set-styles) --------------------------------------------------------------------
function cssColor (v) {
  if (!v) return null
  const value = String(v).trim()
  if (value.includes('#') || /^[a-z]+$/i.test(value) || value.startsWith('rgb')) return value
  const parts = value.split(',').length
  return parts === 3 ? `rgb(${value})` : parts === 4 ? `rgba(${value})` : value
}
const withUnit = (v) => (/^\d+(\.\d+)?$/.test(String(v).trim()) ? String(v).trim() + 'px' : v)
const cssSafe = (v) => String(v).replace(/[{}<>;]/g, '')

function buildCss (campaign, o) {
  const id = '#edz-ov-' + o.id
  const out = []
  if (campaign.type === 'top-banner') out.push(`${id}.edz-ov-mask{height:${o.bannerHeight ? cssSafe(o.bannerHeight) : 'auto'};}`)
  if (cssColor(o.maskColor)) out.push(`${id}.edz-ov-mask{background:${cssSafe(cssColor(o.maskColor))};}`)
  const body = []
  if (cssColor(o.bodyColor)) body.push(`background:${cssSafe(cssColor(o.bodyColor))}`)
  if (o.bodyBorder) body.push(`border:${cssSafe(o.bodyBorder)}`)
  if (o.bodyBorderRadius) body.push(`border-radius:${cssSafe(withUnit(o.bodyBorderRadius))}`)
  if (cssColor(o.bodyTextColor)) body.push(`color:${cssSafe(cssColor(o.bodyTextColor))}`)
  if (body.length) out.push(`${id} .edz-ov-body{${body.join(';')};}`)
  if (o.bodyMaxWidth) {
    out.push(`${id} .edz-ov-body{width:${cssSafe(o.bodyMaxWidth)};}`)
    if (String(o.bodyMaxWidth).includes('px')) out.push(`@media (max-width:${cssSafe(o.bodyMaxWidth)}){${id} .edz-ov-body{width:94%;}}`)
  }
  if (cssColor(o.bodyHeadersColor)) {
    const c = cssSafe(cssColor(o.bodyHeadersColor))
    out.push(['h1', 'h2', 'h3', 'h4'].map((h) => `${id} .edz-ov-body ${h}`).join(',') + `{color:${c};}`)
  }
  if (cssColor(o.bodyLinkColor)) out.push(`${id} .edz-ov-body a{color:${cssSafe(cssColor(o.bodyLinkColor))};}`)
  if (o.screens === 'desktop') out.push(`@media (max-width:768px){${id}{display:none !important;}}`)
  else if (o.screens === 'mobile') out.push(`@media (min-width:768px){${id}{display:none !important;}}`)
  // Custom styles: PHP stored a raw <style> block; keep only the CSS inside it.
  if (o.styles) {
    const blocks = [...o.styles.matchAll(/<style[^>]*>([\s\S]*?)<\/style>/gi)].map((m) => m[1])
    const css = blocks.length ? blocks.join('\n') : (o.styles.includes('<') ? '' : o.styles)
    if (css) out.push(css.replace(/<\/?[a-z][^>]*>/gi, ''))
  }
  return out.join('\n')
}

function bodyStyle (o) {
  return o.backgroundImageUrl
    ? { background: `url('${mediaUrl(o.backgroundImageUrl)}') center center / cover no-repeat` }
    : null
}

function maskClass (item) {
  if (item.campaign.type === 'top-banner') return 'edz-ov--banner'
  if (item.overlay.template === 'newsletter-corner' || item.overlay.template === 'promotional-corner-ad') return 'edz-ov--corner'
  return 'edz-ov--modal'
}
const isNewsletter = (item) => item.overlay.template === 'newsletter-corner' || item.overlay.template === 'emailz-direct-newsletter'
const minAge = (item) => item.overlay.ageRestriction || 18

// ---- show / close / track -----------------------------------------------------------------------
function show (item) {
  if (item.visible || item.dead) return
  item.visible = true
  layoutApi.trackOverlayView(item.overlay.id)
}
function close (item) {
  item.visible = false
  item.dead = true
  remember(item)
}
function convert (item) {
  layoutApi.trackOverlayConversion(item.overlay.id)
}
function convertAndClose (item) {
  convert(item)
  close(item)
}
function onMaskClick (item, e) {
  if (item.overlay.closeOffClick && e.target === e.currentTarget) close(item)
}
function go (url) {
  const target = siteUrl(url)
  if (isInternalUrl(target)) router.push(target)
  else window.location.href = target
}
function promoClick (item, e) {
  e.preventDefault()
  convert(item)
  close(item)
  go(item.overlay.url)
}

async function subscribe (item) {
  item.error = ''
  if (!item.email) { item.error = 'Please enter your email address'; return }
  item.busy = true
  try {
    await newsletterApi.subscribe(item.email)
    convert(item)
    remember(item)
    if (item.overlay.url) { close(item); go(item.overlay.url) } else item.done = true
  } catch {
    item.error = 'There was an error with your submission'
  } finally {
    item.busy = false
  }
}

function checkAge (item) {
  const { year, month, day } = item.dob
  if (!year || !month || !day) { item.error = 'Please enter your date of birth'; return }
  const now = new Date()
  let age = now.getFullYear() - year
  if (now.getMonth() + 1 < month || (now.getMonth() + 1 === Number(month) && now.getDate() < day)) age--
  if (age >= minAge(item)) {
    convertAndClose(item)
    if (item.overlay.url) go(item.overlay.url)
  } else {
    item.error = 'Sorry you are not of age to view the contents of this site'
  }
}

function submitSurvey (item) {
  // PHP emailed the answers through its exit.post route; there is no feedback inbox here yet, so the
  // submission counts as the campaign's conversion and suppresses it for the cookie lifetime.
  convert(item)
  remember(item)
  item.done = true
  setTimeout(() => { item.visible = false; item.dead = true }, 2500)
}

// ---- delay rules (PHP set-cookies) --------------------------------------------------------------
function later (ms, fn) {
  const t = setTimeout(fn, Math.max(0, ms))
  cleanups.push(() => clearTimeout(t))
}
function listen (target, event, fn, opts) {
  target.addEventListener(event, fn, opts)
  cleanups.push(() => target.removeEventListener(event, fn, opts))
}
function afterPageViews (item, fn) {
  const views = getCookie(pvKey(item))
  if (views >= item.campaign.delayPageViews) fn()
  else if (!views) setCookie(pvKey(item), 2, item.campaign.cookieLifeDays)
  else setCookie(pvKey(item), views + 1, item.campaign.cookieLifeDays)
}
function inSequence (item) {
  const page = parseInt(route.query.page, 10) || 1
  return (item.campaign.sequence || []).includes(page)
}
function isTouch () {
  return ('ontouchstart' in window) || window.matchMedia('(pointer: coarse)').matches
}

function arm (item) {
  const c = item.campaign
  if (suppressed(item)) return
  const seconds = (Number(c.delaySeconds) || 0) * 1000
  const showIt = () => { if (!suppressed(item)) show(item) }
  switch (c.delayType) {
    case 'seconds':
      later(seconds, showIt)
      break
    case 'pages':
      afterPageViews(item, showIt)
      break
    case 'both':
      afterPageViews(item, () => later(seconds, showIt))
      break
    case 'trigger':
    case 'trigger_hover': {
      const cls = (item.overlay.trigger || '').trim().replace(/^\./, '')
      if (!cls) break
      listen(document, c.delayType === 'trigger' ? 'click' : 'mouseover', (e) => {
        if (e.target.closest && e.target.closest('.' + CSS.escape(cls))) showIt()
      })
      break
    }
    case 'scroll': {
      const at = parseFloat(String(item.overlay.scrollTo || '').replace('px', ''))
      if (!at) break
      const onScroll = () => { if (window.scrollY + window.innerHeight / 2 > at) showIt() }
      listen(window, 'scroll', onScroll, { passive: true })
      break
    }
    case 'inactivity': {
      if (!seconds) break
      let t = null
      const restart = () => { clearTimeout(t); t = setTimeout(showIt, seconds) }
      ;['mousemove', 'mousedown', 'keypress', 'touchmove'].forEach((ev) => listen(document, ev, restart, { passive: true }))
      cleanups.push(() => clearTimeout(t))
      restart()
      break
    }
    case 'sequence':
      if (inSequence(item)) showIt()
      break
    case 'sequence_delay':
      if (inSequence(item)) later(seconds, showIt)
      break
    case 'exit': {
      let hit = false
      const fire = () => { if (!hit) { hit = true; showIt() } }
      later(3000, () => listen(document, 'mouseleave', (e) => { if (e.clientY < 0) fire() }))
      if (isTouch()) {
        let active = false
        let lowest = window.scrollY
        listen(window, 'scroll', () => {
          const st = window.scrollY
          if (st > window.innerHeight) active = true
          if (!active) return
          if (st > lowest) lowest = st
          else if (st < lowest - 500) fire()
        }, { passive: true })
      }
      break
    }
    default:
      showIt()
  }
}

// ---- load per page --------------------------------------------------------------------------------
function teardown () {
  cleanups.forEach((fn) => fn())
  cleanups = []
}

function pageContext () {
  const name = String(route.name || '')
  // Home hosts the "home-page" CMS page widgets/overlays, like PHP page 33.
  const pageSlug = name === 'shop-cms-page' ? route.params.slug : name === 'shop-home' ? 'home-page' : undefined
  // Template flags (PHP $ov_active_flag): the route's meta.overlayFlag, else its name without "shop-".
  const flags = [route.meta?.overlayFlag, name.replace(/^shop-/, '')].filter(Boolean).join(',')
  return { path: route.path, pageSlug, flags }
}

async function load () {
  const token = ++loadToken
  teardown()
  let campaigns = []
  try {
    campaigns = await layoutApi.overlays(pageContext())
  } catch {
    campaigns = []
  }
  if (token !== loadToken) return
  items.value = (campaigns || [])
    .filter((c) => c.overlays && c.overlays.length)
    .map((campaign) => {
      const overlay = campaign.overlays[Math.floor(Math.random() * campaign.overlays.length)]
      return reactive({
        campaign,
        overlay,
        css: buildCss(campaign, overlay),
        visible: false,
        dead: false,
        busy: false,
        done: false,
        error: '',
        email: '',
        reason: '',
        feedback: '',
        dob: { month: '', day: '', year: thisYear }
      })
    })
  await nextTick()
  if (token !== loadToken) return
  items.value.forEach(arm)
}

watch(() => route.fullPath, load, { immediate: true })
onBeforeUnmount(teardown)
</script>

<style lang="scss">
/* PHP overlays/include base styles, plus layout variants for corner and top-banner templates. */
.edz-ov-mask {
  z-index: 9999;
  position: fixed;
  top: 0;
  left: 0;
  width: 100%;
  height: 100%;
  background: rgba(0, 0, 0, 0.85);
  box-sizing: border-box;
}
.edz-ov-body {
  max-width: 94%;
  padding: 15px;
  box-sizing: border-box;
  position: absolute;
  top: 50%;
  left: 50%;
  transform: translate(-50%, -50%);
  background: #fff;
  color: #222;
  max-height: 94vh;
  overflow: auto;

  a { cursor: pointer; }
  .promo-img { max-width: 100%; display: block; margin: 0 auto; }
  .promo-hold { position: relative; }
  .edz-ov-close { display: inline-block; text-decoration: underline; }
  .edz-ov-close2 { position: absolute; top: 0; right: 0; line-height: 1em; text-decoration: none; }
  .edz-close { float: right; margin: 0 6px 6px 0; text-decoration: none; display: inline-flex; align-items: center; }
  .edz-ov-msg { margin: 8px 0; font-weight: 600; }
  .btn {
    display: inline-block;
    padding: 9px 16px;
    border: 0;
    background: var(--sf-accent, #1d1d1d);
    color: #fff !important;
    font-weight: 600;
    text-decoration: none;
    cursor: pointer;
  }
  .field-hold { position: relative; margin-top: 8px; }
  .field-hold .email { width: 100%; padding: 10px 80px 10px 10px; border: 1px solid #ccc; color: #222; font-size: 13px; box-sizing: border-box; }
  .field-hold .email + .btn { position: absolute; top: 0; right: 0; bottom: 0; padding: 0 10px; font-size: 12px; }
  .edz-ov-dob { display: flex; gap: 8px; margin: 8px 0; label { flex: 1; display: flex; flex-direction: column; font-size: 13px; } select { padding: 6px; } }
  .edz-ov-survey { display: flex; flex-wrap: wrap; gap: 12px; margin: 10px 0; }
  .edz-ov-survey__reasons { flex: 1 1 240px; display: flex; flex-direction: column; gap: 4px; }
  .edz-ov-survey__feedback { flex: 1 1 240px; display: flex; flex-direction: column; gap: 8px; textarea { min-height: 110px; padding: 8px; } .btn { align-self: flex-end; } }
}
.edz-ov--modal .edz-ov-body { width: 600px; }
.edz-ov--corner {
  top: auto;
  bottom: 0;
  height: auto;
  max-width: 320px;
  background: transparent;
  .edz-ov-body { position: static; transform: none; max-width: none; width: 100%; text-align: center; }
}
.edz-ov--banner {
  position: static;
  height: auto;
  z-index: auto;
  .edz-ov-body { position: static; transform: none; max-width: none; width: 100%; max-height: none; text-align: center; background: var(--sf-accent, #b71c1c); color: #fff; }
}
.edz-ov-fade-enter-active, .edz-ov-fade-leave-active { transition: opacity 0.4s; }
.edz-ov-fade-enter-from, .edz-ov-fade-leave-to { opacity: 0; }
</style>
