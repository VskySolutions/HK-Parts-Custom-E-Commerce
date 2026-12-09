<template>
  <div class="sf-newsletter bg-09 text-white">
    <div class="sf-container q-py-xl">
        <div class="text-center">
          <div class="text-h5 text-weight-bold">Join our newsletter</div>
          <div class="text-body1 q-mt-xs" style="opacity: 0.85">
            Subscribe for new arrivals, exclusive offers and more.
          </div>
        </div>
        <div class="row text-center q-mt-lg justify-center">
          <NewsletterForm class="col-md-6 col-sm-8 col-xs-12" />
        </div>
    </div>
  </div>
</template>

<script setup>
/* Porto newsletter strip (WO-110): full-width dark section wrapping the shared NewsletterForm. */
import NewsletterForm from 'modules/storefront/components/NewsletterForm.vue'
</script>
