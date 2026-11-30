
<template>
  <q-drawer
    :model-value="modelValue"
    side="right"
    overlay
    bordered
    :width="300"
    class="sf-mobile-nav bg-20"
    @update:model-value="$emit('update:modelValue', $event)"
  >
    <!-- <div class="sf-mobile-nav__head row items-center justify-between q-pa-md">
      <div class="row items-center q-gutter-sm no-wrap">
        <q-icon name="o_widgets" size="20px" />
        <span class="text-weight-bold">All Categories</span>
      </div>

      <q-btn
        flat
        dense
        round
        icon="o_close"
        @click="closeDrawer"
      />
    </div> -->

    <q-scroll-area style="height: calc(100% - 64px)">
      <q-list class="sf-mobile-nav__list">

        <!-- Home -->
        <!-- <q-item
          clickable
          :to="{ name: 'shop-home' }"
          @click="closeDrawer"
        >
          <q-item-section avatar>
            <q-icon name="o_home" />
          </q-item-section>
          <q-item-section>Home</q-item-section>
        </q-item> -->

        <!-- CMS Quick Links -->
        <template v-if="quickPages.length">
          <q-separator />

          <q-item-label header class="text-weight-bold text-grey-7">
            Quick Links
          </q-item-label>

          <q-item
            v-for="pg in quickPages"
            :key="'qp-' + pg.slug"
            clickable
            :to="pageTo(pg)"
            @click="closeDrawer"
          >
            <q-item-section avatar>
              <q-icon name="o_description" />
            </q-item-section>

            <q-item-section>{{ pg.title }}</q-item-section>
          </q-item>
        </template>

        <q-separator />

        <!-- Product Categories -->
        <template v-for="cat in topLevel" :key="cat.id">

          <!-- Category with children Remove attribute from header-class="sf-mobile-nav__parent" -->
          <q-expansion-item
            v-if="hasChildren(cat)"
            :label="cat.name"
            dense
            expand-separator
            expand-icon="o_add"
            class="product-filter-expansion text-dd q-ma-sm bg-33"
          >

            <template v-for="child in cat.children" :key="child.id">

              <!-- Child with further children -->
              <q-expansion-item
                v-if="hasChildren(child)"
                dense
                expand-separator
                expand-icon="o_add"
                class="product-filter-expansion"
              >
                <template #header>
                  <q-item-section>
                    <router-link
                      :to="categoryTo(child)"
                      class="sf-mobile-nav__child-parent"
                      @click.stop="closeDrawer"
                    >
                      {{ child.name }}
                    </router-link>
                  </q-item-section>
                </template>

                <q-item
                  v-for="subChild in child.children"
                  :key="subChild.id"
                  clickable
                  :to="categoryTo(subChild)"
                  class="q-ml-sm"
                  @click="closeDrawer"
                >
                  <q-item-section class="sf-mobile-nav__category">
                    {{ subChild.name }}
                  </q-item-section>

                  <q-item-section side>
                    <q-icon
                      name="o_arrow_right"
                      class="text-grey-6"
                      size="17px"
                    />
                  </q-item-section>
                </q-item>
              </q-expansion-item>

              <!-- Child without further children Remove attribute - class="sf-mobile-nav__category" -->
              <q-item
                v-else
                clickable
                :to="categoryTo(child)"
                class="q-pl-lg bg-20"
                @click="closeDrawer"
              >
                <q-item-section>
                  {{ child.name }}
                </q-item-section>

                <q-item-section side>
                  <q-icon
                    name="o_arrow_right"
                    class="text-grey-6"
                    size="17px"
                  />
                </q-item-section>
              </q-item>

            </template>
          </q-expansion-item>

          <!-- Category without children Removed attribute class="sf-mobile-nav__category" -->
          <q-item
            v-else
            clickable
            :to="categoryTo(cat)"
            @click="closeDrawer"
            class="sf-mobile-nav__category text-dd q-ma-sm"
          >
            <q-item-section>{{ cat.name }}</q-item-section>
          </q-item>

        </template>
      </q-list>
        <div @click="closeDrawer" class="text-center bg-61 text-white q-pa-md cursor-pointer text-uppercase q-ma-sm">
            <q-icon name="o_arrow_left" color="white" size="20px" /> Continue
        </div>
    </q-scroll-area>
  </q-drawer>
</template>

<script setup>
import { computed, onMounted } from 'vue'
import { useCategories } from 'modules/storefront/composables/useCategories'

const props = defineProps({
  modelValue: {
    type: Boolean,
    default: false
  },
  quickPages: {
    type: Array,
    default: () => []
  }
})

const emit = defineEmits(['update:modelValue'])

const { menuCategories: categories, loadCategories } = useCategories()

// Find Top Level root
const menuRoot = computed(() => {
  return categories.value.find(
    c => c.name?.trim().toLowerCase() === 'top level'
  ) || null
})

// Display Top Level children, excluding Featured Products
const topLevel = computed(() => {
  return (menuRoot.value?.children || []).filter(
    c => c.name?.trim().toLowerCase() !== 'featured products'
  )
})

function closeDrawer () {
  emit('update:modelValue', false)
}

function hasChildren (cat) {
  return !!(cat?.children?.length)
}

function categoryTo (cat) {
  return {
    name: 'shop-category',
    params: { idOrSlug: cat.slug || cat.id }
  }
}

function pageTo (pg) {
  return {
    name: 'shop-cms-page',
    params: { slug: pg.slug }
  }
}

onMounted(loadCategories)
</script>
<style scoped lang="scss">
.sf-mobile-nav {
  .sf-mobile-nav__head {
    color: #fff;
    background: linear-gradient(135deg, var(--sf-primary) 0%, rgba(0, 0, 0, 0.88) 100%);

    .q-btn { color: #fff; }
  }
  .sf-mobile-nav__list { font-size: 13.5px; }
  .sf-mobile-nav__parent { font-weight: 600; color: var(--sf-heading); }
  .sf-mobile-nav__child-parent { 
    font-weight: 400; 
    color: var(--sf-accent) !important;
    text-decoration: none;
   }
  .sf-mobile-nav__all { color: var(--sf-accent); font-weight: 600; }
  .sf-mobile-nav__category{
    color: var(--sf-accent); font-weight: 400;
  }
  .sf-mobile-nav__count {
    font-size: 11px;
    font-weight: 600;
    color: var(--sf-muted);
    background: var(--sf-surface-alt);
    border-radius: 10px;
    padding: 1px 7px;
  }
}
</style>