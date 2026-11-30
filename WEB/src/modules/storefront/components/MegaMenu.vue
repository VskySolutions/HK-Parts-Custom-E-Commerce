<template>
  <nav class="sf-megamenu bg-09">
    <div class="sf-container row items-center">
      <!-- ===== Desktop Navigation ===== -->
      <div class="gt-sm row items-center full-width">
        <div class="row items-center sf-megamenu__bar justify-center">
          <div v-for="cat in topLevel" :key="cat.id" class="sf-megamenu__item">
            <button
              v-if="hasChildren(cat)"
              type="button"
              class="sf-megamenu__link text-white sf-megamenu__toggle"
              :class="{
                'sf-megamenu__link--active':
                  activeId === cat.id || openId === cat.id
              }"
              :aria-expanded="openId === cat.id"
              aria-haspopup="true"
              @mouseenter="openMenu(cat.id)"
              @mouseleave="scheduleClose"
            >
              {{ cat.name }}
              <span><q-icon name="o_arrow_drop_down" size="20px" /></span>

              <q-menu
                :model-value="openId === cat.id"
                no-parent-event
                anchor="bottom left"
                self="top left"
                :offset="[0, 1]"
                class="sf-mm-panel bg-09"
                transition-show="jump-down"
                transition-hide="jump-up"
                @update:model-value="val => !val && closeMenu()"
              >
                <div
                  class="sf-mm-panel__body sf-mm-direct"
                  @mouseenter="cancelClose"
                  @mouseleave="scheduleClose"
                >
                  <div
                    v-for="child in cat.children"
                    :key="child.id"
                    class="sf-mm-direct__item"
                  >
                    <template v-if="hasChildren(child)">
                      <router-link
                        class="sf-mm-group__title text-white"
                        :to="categoryTo(child)"
                        v-close-popup
                      >
                        {{ child.name }}
                      </router-link>

                      <router-link
                        v-for="sub in child.children"
                        :key="sub.id"
                        class="sf-mm-link text-white"
                        :to="categoryTo(sub)"
                        v-close-popup
                      >
                        {{ sub.name }}
                      </router-link>
                    </template>

                    <router-link
                      v-else
                      class="sf-mm-link sf-mm-direct__link text-white"
                      :to="categoryTo(child)"
                      v-close-popup
                    >
                      {{ child.name }}
                    </router-link>
                  </div>
                </div>
              </q-menu>
            </button>

            <!-- Category without children -->
            <router-link
              v-else
              class="sf-megamenu__link text-white"
              :class="{
                'sf-megamenu__link--active': activeId === cat.id
              }"
              :to="categoryTo(cat)"
            >
              {{ cat.name }}
            </router-link>
          </div>
        </div>

        <!-- CMS Quick Access Pages -->
        <router-link
          v-for="pg in inlinePages"
          :key="'qp-' + pg.slug"
          class="sf-megamenu__link"
          :class="{ 'sf-megamenu__link--active': isActivePage(pg) }"
          :to="pageTo(pg)"
        >
          {{ pg.title }}
        </router-link>

        <!-- Overflow CMS Pages -->
        <div v-if="overflowPages.length" class="sf-megamenu__item">
          <button
            type="button"
            class="sf-megamenu__link sf-megamenu__toggle"
            :aria-expanded="moreOpen"
          >
            More
            <q-icon
              name="o_expand_more"
              size="17px"
              class="q-ml-xs sf-mm-caret"
              :class="{ 'sf-mm-caret--open': moreOpen }"
            />

            <q-menu
              anchor="bottom left"
              self="top left"
              :offset="[0, 1]"
              @show="moreOpen = true"
              @hide="moreOpen = false"
            >
              <q-list style="min-width: 200px">
                <q-item
                  v-for="pg in overflowPages"
                  :key="'qpo-' + pg.slug"
                  clickable
                  v-close-popup
                  :to="pageTo(pg)"
                >
                  <q-item-section>{{ pg.title }}</q-item-section>
                </q-item>
              </q-list>
            </q-menu>
          </button>
        </div>
      </div>
    </div>
  </nav>
</template>
<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useCategories } from 'modules/storefront/composables/useCategories'
import { useStorefront } from 'modules/storefront/composables/useStorefront'

const route = useRoute()
const router = useRouter()
const { menuCategories: categories, loadCategories } = useCategories()
const { branding } = useStorefront()

// CMS pages the admin flagged "show in top bar" ([{ title, slug }]), loaded by storefront_layout.
const props = defineProps({
  quickPages: { type: Array, default: () => [] }
})

console.log("Categories Details:", categories)

const drawer = ref(false)
// Id of the top-level category whose bar dropdown is open.
const openId = ref(null)
// "All categories" pillar state + the row currently previewed in its right pane.
const pillarOpen = ref(false)
const previewId = ref(null)
// Overflow menu for quick-access pages beyond what fits inline in the bar.
const moreOpen = ref(false)

const MAX_SUBLINKS = 5
const MAX_COLS = 4
// Quick pages shown inline before collapsing the rest under "More" (the bar clips overflow).
const MAX_INLINE_PAGES = 4

// Show a reasonable number of top-level links in the bar; the pillar/drawer hold the full tree.
// const topLevel = computed(() => categories.value.slice(0, 7))
const isHome = computed(() => route.name === 'shop-home')
const activeId = computed(() => (route.name === 'shop-category' ? route.params.idOrSlug : null))
const preview = computed(() => categories.value.find(c => c.id === previewId.value) || null)
const supportTel = computed(() => 'tel:' + (branding.value.supportPhone || ''))


// Find the Top Level root category
const menuRoot = computed(() => {
  return categories.value.find(
    c => c.name?.trim().toLowerCase() === 'top level'
  ) || null
})

// Display its children directly in navigation
const topLevel = computed(() => {
  return (menuRoot.value?.children || []).filter(
    c => c.name?.trim().toLowerCase() !== 'featured products'
  )
})


// Quick-access CMS pages: the first few render inline, the rest collapse under "More".
const inlinePages = computed(() => (props.quickPages || []).slice(0, MAX_INLINE_PAGES))
const overflowPages = computed(() => (props.quickPages || []).slice(MAX_INLINE_PAGES))
const activePageSlug = computed(() => (route.name === 'shop-cms-page' ? route.params.slug : null))

function pageTo (pg) {
  return { name: 'shop-cms-page', params: { slug: pg.slug } }
}

function isActivePage (pg) {
  return !!pg && pg.slug === activePageSlug.value
}

function hasChildren (cat) {
  return !!(cat && cat.children && cat.children.length)
}

function categoryTo (cat) {
  return { name: 'shop-category', params: { idOrSlug: cat.slug || cat.id } }
}

function goTo (cat) {
  router.push(categoryTo(cat))
}

function visibleChildren (cat) {
  return (cat.children || []).slice(0, MAX_SUBLINKS)
}

function moreCount (cat) {
  return Math.max(0, (cat.children || []).length - MAX_SUBLINKS)
}

// Product total for a branch: own count plus every descendant's.
function totalCount (cat) {
  if (!cat) return 0
  return (cat.productCount || 0) + (cat.children || []).reduce((sum, c) => sum + totalCount(c), 0)
}

// Balance the child groups across up to 4 columns, weighted by how tall each group renders.
function columnsFor (cat) {
  const groups = cat.children || []
  const weight = g => 1 + Math.min((g.children || []).length, MAX_SUBLINKS)
  const total = groups.reduce((s, g) => s + weight(g), 0)
  const cols = Math.min(MAX_COLS, Math.max(1, Math.ceil(groups.length / 2)))
  const target = total / cols
  const out = []
  let bucket = []
  let used = 0
  for (const g of groups) {
    bucket.push(g)
    used += weight(g)
    if (used >= target && out.length < cols - 1) {
      out.push({ key: out.length, items: bucket })
      bucket = []
      used = 0
    }
  }
  if (bucket.length) out.push({ key: out.length, items: bucket })
  return out
}

// Keep the panel proportional to how many columns it actually renders.
function panelStyle (cat) {
  const cols = columnsFor(cat).length
  return { '--sf-mm-cols': cols, minWidth: (cols * 210 + 250) + 'px' }
}

function onPillarShow () {
  pillarOpen.value = true
  if (!previewId.value || !categories.value.some(c => c.id === previewId.value)) {
    previewId.value = categories.value.length ? categories.value[0].id : null
  }
}

function openMobileDrawer () {
  drawer.value = true
}


// const openId = ref(null)
let closeTimer = null

function openMenu (id) {
  clearTimeout(closeTimer)
  openId.value = id
}

function scheduleClose () {
  clearTimeout(closeTimer)

  closeTimer = setTimeout(() => {
    openId.value = null
  }, 150)
}

function cancelClose () {
  clearTimeout(closeTimer)
}

function closeMenu () {
  clearTimeout(closeTimer)
  openId.value = null
}


onMounted(loadCategories)

defineExpose({
  openMobileDrawer
})
</script>
<style scoped lang="scss">

.sf-mm-direct {
  display: flex;
  flex-direction: column;
  min-width: 300px;
  max-width: 420px;
  padding: 12px 0;
}

.sf-mm-direct__item {
  display: flex;
  flex-direction: column;
  padding: 0 18px;
}

.sf-mm-direct__link {
  padding: 0px 0;
}

.sf-mm-direct .sf-mm-group__title {
  padding: 9px 0;
}

.sf-mm-direct .sf-mm-link:hover,
.sf-mm-direct .sf-mm-group__title:hover {
  color: var(--sf-primary);
}
.sf-megamenu {
  --sf-mm-height: 50px;
  background: #fff;
  border-bottom: 1px solid var(--sf-border);
  box-shadow: 0 2px 10px rgba(0, 0, 0, 0.05);
  max-height: 400px;
  opacity: 1;
  transform: translateY(0);
  overflow: visible;
  transition:
    max-height 0.35s ease,
    opacity 0.25s ease,
    transform 0.35s ease;

  @media (max-width: 1023px) {
    background: var(--sf-accent);
  }

  .sf-megamenu__bar {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    flex: 1 1 auto;
    min-width: 0;
    overflow: visible;
  }

  .sf-megamenu__item {
    display: inline-flex;
    flex: 0 0 auto;
  }

  .sf-megamenu__link {
    position: relative;
    display: inline-flex;
    align-items: center;
    min-height: var(--sf-mm-height);
    height: auto;
    padding: 0 15px;
    font-family: var(--sf-font);
    font-size: 13px;
    font-weight: 600;
    color: var(--sf-heading);
    text-transform: uppercase;
    letter-spacing: 0.4px;
    text-decoration: none;
    white-space: nowrap;
    cursor: pointer;
    background: none;
    border: 0;
    transition: color var(--sf-transition);
  }

  &.sf-megaMenu--collapsed {
    max-height: 0;
    opacity: 0;
    transform: translateY(-10px);
    pointer-events: none;
    overflow: hidden;
    border: 0;
    box-shadow: none;
  }
}
</style>