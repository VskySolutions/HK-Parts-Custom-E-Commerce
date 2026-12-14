<template>
  <q-page class="storefront-root">
    <div class="sf-container q-py-lg">
      <div v-if="loading" class="row justify-center q-py-xl"><q-spinner color="primary" size="42px" /></div>

      <q-banner v-else-if="notFound" class="bg-grey-2 rounded-borders q-my-md">
        This article was not found.
        <template #action>
          <q-btn flat no-caps color="primary" label="Media Center" :to="{ name: 'shop-media-center' }" />
        </template>
      </q-banner>

      <article v-else-if="entry" class="cms-media-detail">
        <nav class="sf-crumbs" aria-label="Breadcrumb">
          <router-link class="sf-crumbs__link" :to="{ name: 'shop-home' }">
            <q-icon name="o_home" size="15px" /> Home
          </router-link>
          <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
          <router-link class="sf-crumbs__link" :to="{ name: 'shop-media-center' }">Media Center</router-link>
          <template v-if="entry.categoryName">
            <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
            <router-link class="sf-crumbs__link" :to="{ name: 'shop-media-category', params: { slug: entry.categorySlug } }">{{ entry.categoryName }}</router-link>
          </template>
          <q-icon name="o_chevron_right" size="16px" class="sf-crumbs__sep" />
          <h1 class="sf-crumbs__current">{{ heading || entry.name }}</h1>
        </nav>

        <!-- PHP: "June 3rd, 2020 | tag, tag" under the title -->
        <div v-if="postedOn || entry.tags?.length" class="text-caption text-grey-7 q-mb-md">
          <span v-if="postedOn">Posted <b>{{ postedOn }}</b></span>
          <span v-if="postedOn && entry.tags?.length"> | </span>
          <span v-if="entry.tags?.length">{{ entry.tags.join(', ') }}</span>
        </div>

        <div v-if="videoId" class="cms-media-detail__video q-mb-lg">
          <iframe
            :src="'https://www.youtube-nocookie.com/embed/' + videoId"
            title="Video"
            frameborder="0"
            allow="accelerometer; encrypted-media; gyroscope; picture-in-picture"
            allowfullscreen
          />
        </div>
        <img v-else-if="entry.imageUrl" :src="$media(entry.imageUrl)" :alt="entry.imageAlt || entry.name" class="cms-media-detail__img q-mb-lg">

        <h2 v-if="entry.body && entry.bodyHeading" class="cms-media-detail__heading">{{ entry.bodyHeading }}</h2>
        <h2 v-else-if="!entry.body && entry.summaryHeading" class="cms-media-detail__heading">{{ entry.summaryHeading }}</h2>
        <CmsHtml :html="entry.body || entry.summary" class="cms-media-detail__body" />

        <EntryExtras :entry="entry" class="q-mt-lg" />

        <div class="row q-gutter-sm q-mt-lg">
          <q-btn v-if="entry.documentUrl" unelevated no-caps color="primary" icon="o_cloud_download" label="Download" :href="$media(entry.documentUrl)" target="_blank" />
          <q-btn v-if="entry.url" outline no-caps color="primary" icon="o_open_in_new" :label="entry.urlLabel || 'Read more'" :href="entry.url" target="_blank" rel="noopener" />
          <q-btn flat no-caps color="primary" icon="o_arrow_back" label="Back to Media Center" :to="{ name: 'shop-media-center' }" />
        </div>

        <!-- Related products (PHP: the entry's linked products that are in stock, as a product slider) -->
        <section v-if="relatedProducts.length" class="q-mt-xl">
          <h2 class="cms-media-detail__heading">Related Products</h2>
          <ProductCarousel :products="relatedProducts" />
        </section>

        <!-- Comments (Layout → Components → Media "Comments" switch; PHP components_comments) -->
        <section v-if="entry.commentsEnabled" class="cms-media-comments q-mt-xl">
          <h2 v-if="comments.length" class="cms-media-detail__heading">Comments<span v-if="commentCount"> ({{ commentCount }})</span></h2>
          <div v-for="c in comments" :key="c.id" class="cms-media-comment">
            <div class="cms-media-comment__meta"><strong>{{ c.author }}</strong> · {{ formatDate(c.createdOnUtc) }}</div>
            <div class="cms-media-comment__text">{{ c.comment }}</div>
            <div v-for="r in c.replies" :key="r.id" class="cms-media-comment cms-media-comment--reply">
              <div class="cms-media-comment__meta"><strong>{{ r.author }}</strong><span v-if="r.isAdminReply" class="text-primary"> (staff)</span> · {{ formatDate(r.createdOnUtc) }}</div>
              <div class="cms-media-comment__text">{{ r.comment }}</div>
            </div>
          </div>

          <q-banner v-if="commentSent" class="bg-green-1 text-green-9 rounded-borders q-mt-md">
            Your comment was submitted successfully, please allow us time to approve the comment before it is posted.
          </q-banner>

          <!-- PHP detail.blade: a "Leave a Comment" button that opens the form (Name, Comment, reCAPTCHA, Submit Comment) -->
          <div v-if="!commentFormOpen" class="text-center q-mt-lg">
            <q-btn unelevated no-caps color="primary" label="Leave a Comment" @click="openCommentForm" />
          </div>
          <q-form v-else class="cms-media-comment-form q-mt-lg" @submit.prevent="submitComment">
            <h2 class="cms-media-detail__heading">Leave a Comment</h2>
            <q-input v-model="commentForm.author" outlined dense placeholder="Name" aria-label="Name" maxlength="200" :rules="[(v) => !!(v && v.trim()) || 'Enter your name']" />
            <q-input v-model="commentForm.comment" outlined type="textarea" placeholder="Comment" aria-label="Comment" maxlength="5000" input-style="min-height: 120px" :rules="[(v) => !!(v && v.trim()) || 'Enter a comment']" />
            <RecaptchaBox ref="recaptchaRef" form-type="comment" class="q-mb-md" />
            <div class="row justify-end">
              <q-btn type="submit" unelevated color="primary" label="Submit Comment" :loading="commentBusy" />
            </div>
          </q-form>
        </section>
      </article>
    </div>
  </q-page>
</template>

<script setup>
/* Media Center article (PHP DefaultController::buildMediaDetail, /media/{slug}). */
import { ref, reactive, computed, watch } from 'vue'
import { useRoute } from 'vue-router'
import { getApiErrorMessage } from 'services/api'
import { useNotify } from 'composables/useNotify'
import { useStorefrontSeo } from 'composables/useStorefrontSeo'
import { layoutApi, youtubeId } from 'modules/storefront/layout-api'
import CmsHtml from 'modules/storefront/components/layout/CmsHtml.vue'
import EntryExtras from 'modules/storefront/components/layout/EntryExtras.vue'
import ProductCarousel from 'modules/storefront/components/ProductCarousel.vue'
import { storefrontApi } from 'modules/storefront/api'
import RecaptchaBox from 'modules/storefront/components/RecaptchaBox.vue'

const route = useRoute()
const notify = useNotify()
const entry = ref(null)
const loading = ref(true)
const notFound = ref(false)

const videoId = computed(() => youtubeId(entry.value?.videoUrl))
const postedOn = computed(() => {
  if (!entry.value?.date) return ''
  const d = new Date(entry.value.date)
  return isNaN(d) ? '' : d.toLocaleDateString('en-US', { year: 'numeric', month: 'long', day: 'numeric' })
})

// H1: the entry's "H1 Tag" (Content tab), then the SEO tab, then the title. SEO comes from the entry's SEO tab.
const { heading: seoHeading } = useStorefrontSeo(() => entry.value && {
  seo: entry.value.seo,
  title: entry.value.name,
  description: entry.value.summary || entry.value.body || '',
  image: entry.value.imageUrl,
  type: 'article'
})
const heading = computed(() => entry.value?.h1Tag || seoHeading.value)

function formatDate (v) {
  const d = new Date(v)
  return isNaN(d) ? '' : d.toLocaleDateString('en-US', { year: 'numeric', month: 'long', day: 'numeric' })
}

// ---- comments ----
const comments = ref([])
const commentCount = computed(() => comments.value.reduce((n, c) => n + 1 + (c.replies?.length || 0), 0))
const commentForm = reactive({ author: '', comment: '' })
const commentBusy = ref(false)
const commentSent = ref(false)
const commentFormOpen = ref(false)
const recaptchaRef = ref(null)

function openCommentForm () {
  commentSent.value = false
  commentFormOpen.value = true
}

async function loadComments (slug) {
  comments.value = []
  if (!entry.value?.commentsEnabled) return
  try { comments.value = await layoutApi.comments('media', slug) } catch { /* none */ }
}

// ---- related products (PHP: linked products in stock only) ----
const relatedProducts = ref([])

async function loadRelated () {
  relatedProducts.value = []
  const ids = (entry.value?.products || []).map((p) => p.id)
  if (!ids.length) return
  try {
    const rows = await storefrontApi.recentlyViewed(ids)
    relatedProducts.value = (Array.isArray(rows) ? rows : []).filter((p) => !p.markedOutOfStock && p.stockQuantity > 0)
  } catch { /* none */ }
}

async function submitComment () {
  let recaptchaToken = null
  try {
    recaptchaToken = recaptchaRef.value ? await recaptchaRef.value.getToken() : null
  } catch (e) {
    notify.warning(e.message)
    return
  }
  commentBusy.value = true
  try {
    await layoutApi.postComment('media', route.params.slug, {
      author: commentForm.author.trim(),
      comment: commentForm.comment.trim(),
      recaptchaToken
    })
    commentSent.value = true
    commentFormOpen.value = false
    Object.assign(commentForm, { author: '', comment: '' })
  } catch (e) {
    notify.error(getApiErrorMessage(e))
    recaptchaRef.value?.reset()
  } finally {
    commentBusy.value = false
  }
}

watch(() => route.params.slug, async (slug) => {
  loading.value = true
  notFound.value = false
  entry.value = null
  commentSent.value = false
  commentFormOpen.value = false
  try {
    entry.value = await layoutApi.entry('media', slug)
    loadComments(slug)
    loadRelated()
  } catch {
    notFound.value = true
  } finally {
    loading.value = false
  }
}, { immediate: true })
</script>

<style scoped lang="scss">
.cms-media-detail__video { position: relative; aspect-ratio: 16 / 9; max-width: 900px; iframe { position: absolute; inset: 0; width: 100%; height: 100%; } }
.cms-media-detail__img { max-width: 100%; display: block; }
.cms-media-detail__heading { font-size: 22px; font-weight: 700; margin: 0 0 12px; }
.cms-media-comment { padding: 12px 0; border-top: 1px solid #e6e6e6; }
.cms-media-comment--reply { margin-left: 28px; border-top: none; border-left: 3px solid #e6e6e6; padding: 8px 0 8px 12px; }
.cms-media-comment__meta { font-size: 13px; color: #666; margin-bottom: 4px; }
.cms-media-comment__text { white-space: pre-line; }
.cms-media-detail__body { font-size: 15px; line-height: 1.75; :deep(img) { max-width: 100%; height: auto; } }
</style>
