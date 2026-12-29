<template>
  <section v-if="widget.entries.length" class="cms-w-features" :style="bg">
    <div class="cms-w-features__shade" />
    <div class="sf-container cms-w-features__inner">
      <h2 class="cms-w-features__heading">{{ widget.heading }}</h2>
      <CmsHtml v-if="widget.summary" :html="widget.summary" class="text-center q-mb-md" />
      <div class="row q-col-gutter-xl justify-center q-pt-md">
        <div v-for="f in widget.entries" :key="f.id" class="col-12 col-md-6 q-mt-lg">
          <div class="row no-wrap items-start q-gutter-md">
            <div class="cms-w-features__icon"><q-icon :name="faIcon(f.alt1) || 'o_check_circle'" :size="$q.screen.width < 600 ? '20px' : '34px'" /></div>
            <div class="col">
              <h4 class="cms-w-features__title">{{ f.name }}</h4>
              <div v-if="f.summaryHeading" class="text-weight-bold q-mb-xs">{{ f.summaryHeading }}</div>
              <CmsHtml :html="f.summary" class="cms-w-features__subtitle" />
            </div>
          </div>
        </div>
      </div>
    </div>
  </section>
</template>

<script setup>
/* Widget template "features-section" (PHP components/Widgets/features-section): icon + title + summary
   per entry, two per row, over the widget's background image. */
import { computed } from 'vue'
import { mediaUrl } from 'services/api'
import { faIcon } from 'modules/storefront/layout-api'
import CmsHtml from '../CmsHtml.vue'

const props = defineProps({ widget: { type: Object, required: true } })
const bg = computed(() => props.widget.imageUrl ? { backgroundImage: `url('${mediaUrl(props.widget.imageUrl)}')` } : null)
</script>

<style scoped lang="scss">
.cms-w-features {
  position: relative;
  background: #1d1d1d center / cover no-repeat fixed;
  color: #fff;
  padding: 56px 0 60px;
}
.cms-w-features__shade { position: absolute; inset: 0; background: rgba(0, 0, 0, 0.6); }
.cms-w-features__inner { position: relative; }
// .cms-w-features :deep(.cms-w-heading) { color: #fff; margin-bottom: 30px }
.cms-w-features__heading {
  text-align: center;
  font-size: 26px;
  font-weight: 4500;
  line-height: 1.3;
  text-transform: uppercase;
  letter-spacing: normal;
  color: #fff;
  margin: 0 0 30px;

  &::after {
    content: '';
    display: block;
    width: 60px;
    height: 3px;
    background: var(--sf-accent);
    margin: 10px auto 0;
  }

  @media (max-width: 600px) {
    font-size: 22px;
  }
}
.cms-w-features__icon {
  width: 100px; height: 100px; flex: 0 0 100px;
  border: 2px solid var(--sf-accent); border-radius: 50%;
  display: flex; align-items: center; justify-content: center;
  color: #fff;
  background-color: var(--sf-accent);
  @media (max-width: 600px) { width: 48px; height: 48px; flex: 0 0 48px; }
}
.cms-w-features__title { margin-bottom: 15px; font-size: 18px; font-weight: 600; color: #fff; line-height: 1.1; letter-spacing: 2px; }
.cms-w-features__subtitle { padding-top: 10px; line-height: 23px; margin-bottom: 10px; }
.cms-w-features :deep(p) { color: rgba(255, 255, 255, 0.85); margin: 0; font-size: 14px }
</style>
