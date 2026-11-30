/*
 * Catalog module API layer (WO-15).
 *
 * Wraps the admin catalog endpoints exposed by AdminProductsController,
 * AdminCategoriesController, AdminManufacturersController and
 * AdminProductAttributesController. Mirrors the widgetApi style: uses the
 * authenticated `api` instance, `qsSerializer` for query strings and unwraps
 * every response with `unwrap`.
 *
 * Enums are transported as their string names (the API registers a
 * JsonStringEnumConverter): ProductType = Simple|Grouped|WithVariants|
 * Downloadable|GiftCard, GiftCardType = Fixed|OpenAmount, ProductMediaType =
 * Image|Video.
 */
import { api, unwrap, qsSerializer } from 'services/api'

// ---- Products ---------------------------------------------------------------
export const productApi = {
  // Core CRUD
  list (params = {}) {
    return api
      .get('/api/admin/products', { params, paramsSerializer: qsSerializer })
      .then(unwrap)
  },
  get (id) {
    return api.get(`/api/admin/products/${id}`).then(unwrap)
  },
  create (payload) {
    return api.post('/api/admin/products', payload).then(unwrap)
  },
  update (id, payload) {
    return api.put(`/api/admin/products/${id}`, payload).then(unwrap)
  },
  remove (id) {
    return api.delete(`/api/admin/products/${id}`).then(unwrap)
  },
  // Bulk actions from the product list → { affected }.
  bulkSetPublished (productIds, isPublished) {
    return api.post('/api/admin/products/bulk/published', { productIds, isPublished }).then(unwrap)
  },
  bulkDelete (productIds) {
    return api.post('/api/admin/products/bulk/delete', { productIds }).then(unwrap)
  },

  // Variants
  generateVariants (id) {
    return api.post(`/api/admin/products/${id}/variants/generate`).then(unwrap)
  },
  updateVariant (variantId, payload) {
    return api.put(`/api/admin/products/variants/${variantId}`, payload).then(unwrap)
  },
  deleteVariant (variantId) {
    return api.delete(`/api/admin/products/variants/${variantId}`).then(unwrap)
  },

  // Assignments (replace-semantics)
  setCategories (id, categoryIds) {
    return api.put(`/api/admin/products/${id}/categories`, { categoryIds }).then(unwrap)
  },
  setAttributes (id, productAttributeIds) {
    return api.put(`/api/admin/products/${id}/attributes`, { productAttributeIds }).then(unwrap)
  },
  setTags (id, tagNames) {
    return api.put(`/api/admin/products/${id}/tags`, { tagNames }).then(unwrap)
  },
  setTierPrices (id, tiers, productVariantId = null) {
    return api.put(`/api/admin/products/${id}/tier-prices`, { productVariantId, tiers }).then(unwrap)
  },
  // Stores the product is listed in; [] = every store.
  setStores (id, storeIds) {
    return api.put(`/api/admin/products/${id}/stores`, { storeIds }).then(unwrap)
  },
  // [{ productCustomFieldId, value }] — blanks are dropped server-side.
  setCustomFieldValues (id, values) {
    return api.put(`/api/admin/products/${id}/custom-fields`, { values }).then(unwrap)
  },
  // Specification-attribute option ids (Allow International Shipping, Condition, …); replace-semantics.
  setSpecificationValues (id, specificationAttributeOptionIds) {
    return api.put(`/api/admin/products/${id}/specification-values`, { specificationAttributeOptionIds }).then(unwrap)
  },
  // type: 'Related' | 'CrossSell' | 'UpSell' — only relationships of that type are replaced.
  setRelationships (id, type, relatedProductIds) {
    return api.put(`/api/admin/products/${id}/relationships`, { type, relatedProductIds }).then(unwrap)
  },
  // Member products of a Grouped product ("sub products"), in display order.
  setGroupedMembers (id, memberProductIds) {
    return api.put(`/api/admin/products/${id}/grouped-members`, { memberProductIds }).then(unwrap)
  },
  // [{ mediaId, title }] in display order → ProductAttachmentDto[]
  setAttachments (id, attachments) {
    return api.put(`/api/admin/products/${id}/attachments`, { attachments }).then(unwrap)
  },
  // Duplicates the product as an unpublished "(Copy)" draft → the new ProductDto.
  copy (id) {
    return api.post(`/api/admin/products/${id}/copy`).then(unwrap)
  },

  // Video embeds are Media-backed pictures too (added by URL); images use the picture endpoints below.
  addVideo (id, payload) {
    return api.post(`/api/admin/products/${id}/videos`, payload).then(unwrap)
  },

  // Media-library-backed pictures (WO-123): list / assign / remove product pictures.
  listPictures (id) {
    return api.get(`/api/admin/products/${id}/pictures`).then(unwrap)
  },
  assignPicture (id, payload) {
    return api.post(`/api/admin/products/${id}/pictures`, payload).then(unwrap)
  },
  removePicture (pictureId) {
    return api.delete(`/api/admin/products/pictures/${pictureId}`).then(unwrap)
  },

  // Bulk import / export (WO-124 UI over the WO-13 CSV endpoints). Export returns the raw
  // blob response so the caller can trigger a browser download; import posts a multipart file
  // and unwraps the ImportResultDto (Success / Created / Updated / Errors).
  exportCsv (params = {}) {
    return api.get('/api/admin/products/export', { params, paramsSerializer: qsSerializer, responseType: 'blob' })
  },
  importCsv (file) {
    const fd = new FormData()
    fd.append('file', file)
    return api.post('/api/admin/products/import', fd).then(unwrap)
  }
}

// ---- Inventory (per-store stock levels, AdminInventoryController) ------------
export const inventoryApi = {
  // Paged inventory levels, optionally filtered by product and/or store.
  list (params = {}) {
    return api.get('/api/admin/inventory', { params, paramsSerializer: qsSerializer }).then(unwrap)
  },
  // Every stock level held for a product across all stores (product + each variant).
  getForProduct (productId) {
    return api.get(`/api/admin/inventory/${productId}/levels`).then(unwrap)
  },
  // Create/update the level for a (product, variant?, store); LowStockThreshold optional.
  upsertLevel (payload) {
    return api.put('/api/admin/inventory/levels', payload).then(unwrap)
  }
}

// ---- Media (WO-122 two-step upload: prepare -> commit) ----------------------
export const mediaApi = {
  // Step 1: upload bytes in-memory; returns a draft with a suggested SEO file name (no DB write).
  prepare (file) {
    const fd = new FormData()
    fd.append('file', file)
    return api.post('/api/admin/media/prepare', fd).then(unwrap)
  },
  // Step 2: commit the prepared upload with reviewed metadata; returns { mediaId, publicUrl }.
  commit (payload) {
    return api.post('/api/admin/media', payload).then(unwrap)
  }
}

// ---- Categories -------------------------------------------------------------
export const categoryApi = {
  list (params = {}) {
    return api
      .get('/api/admin/categories', { params, paramsSerializer: qsSerializer })
      .then(unwrap)
  },
  tree () {
    return api.get('/api/admin/categories/tree').then(unwrap)
  },
  get (id) {
    return api.get(`/api/admin/categories/${id}`).then(unwrap)
  },
  create (payload) {
    return api.post('/api/admin/categories', payload).then(unwrap)
  },
  update (id, payload) {
    return api.put(`/api/admin/categories/${id}`, payload).then(unwrap)
  },
  remove (id) {
    return api.delete(`/api/admin/categories/${id}`).then(unwrap)
  },
  // Listing facets: brand toggle + ordered specification attribute ids.
  setFilters (id, payload) {
    return api.put(`/api/admin/categories/${id}/filters`, payload).then(unwrap)
  },

  // Media-library-backed pictures (mirrors productApi): list / assign / remove category pictures.
  listPictures (id) {
    return api.get(`/api/admin/categories/${id}/pictures`).then(unwrap)
  },
  assignPicture (id, payload) {
    return api.post(`/api/admin/categories/${id}/pictures`, payload).then(unwrap)
  },
  removePicture (pictureId) {
    return api.delete(`/api/admin/categories/pictures/${pictureId}`).then(unwrap)
  }
}

// ---- Manufacturers ----------------------------------------------------------
export const manufacturerApi = {
  list (params = {}) {
    return api
      .get('/api/admin/manufacturers', { params, paramsSerializer: qsSerializer })
      .then(unwrap)
  },
  get (id) {
    return api.get(`/api/admin/manufacturers/${id}`).then(unwrap)
  },
  create (payload) {
    return api.post('/api/admin/manufacturers', payload).then(unwrap)
  },
  update (id, payload) {
    return api.put(`/api/admin/manufacturers/${id}`, payload).then(unwrap)
  },
  remove (id) {
    return api.delete(`/api/admin/manufacturers/${id}`).then(unwrap)
  }
}

// ---- Tax categories ---------------------------------------------------------
export const taxCategoryApi = {
  list (params = {}) {
    return api
      .get('/api/admin/tax-categories', { params, paramsSerializer: qsSerializer })
      .then(unwrap)
  },
  create (payload) {
    return api.post('/api/admin/tax-categories', payload).then(unwrap)
  }
}

// ---- Product attributes (global library CRUD, WO-15) ------------------------
export const productAttributeApi = {
  list (params = {}) {
    return api
      .get('/api/admin/product-attributes', { params, paramsSerializer: qsSerializer })
      .then(unwrap)
  },
  get (id) {
    return api.get(`/api/admin/product-attributes/${id}`).then(unwrap)
  },
  create (payload) {
    return api.post('/api/admin/product-attributes', payload).then(unwrap)
  },
  update (id, payload) {
    return api.put(`/api/admin/product-attributes/${id}`, payload).then(unwrap)
  },
  remove (id) {
    return api.delete(`/api/admin/product-attributes/${id}`).then(unwrap)
  }
}

// ---- Specification attributes (global library CRUD, WO-15) ------------------
export const specificationAttributeApi = {
  list (params = {}) {
    return api
      .get('/api/admin/specification-attributes', { params, paramsSerializer: qsSerializer })
      .then(unwrap)
  },
  get (id) {
    return api.get(`/api/admin/specification-attributes/${id}`).then(unwrap)
  },
  create (payload) {
    return api.post('/api/admin/specification-attributes', payload).then(unwrap)
  },
  update (id, payload) {
    return api.put(`/api/admin/specification-attributes/${id}`, payload).then(unwrap)
  },
  remove (id) {
    return api.delete(`/api/admin/specification-attributes/${id}`).then(unwrap)
  }
}

// ---- Product custom fields (merchant-defined free-text fields) ---------------
export const productCustomFieldApi = {
  list (params = {}) {
    return api
      .get('/api/admin/product-custom-fields', { params, paramsSerializer: qsSerializer })
      .then(unwrap)
  },
  create (payload) {
    return api.post('/api/admin/product-custom-fields', payload).then(unwrap)
  },
  update (id, payload) {
    return api.put(`/api/admin/product-custom-fields/${id}`, payload).then(unwrap)
  },
  remove (id) {
    return api.delete(`/api/admin/product-custom-fields/${id}`).then(unwrap)
  }
}

export const customFieldTypeOptions = [
  { label: 'Text (single line)', value: 'Text' },
  { label: 'Text area', value: 'TextArea' }
]

// Manual stock-status override; '' = derive from inventory (sent as null).
export const stockStatusOverrideOptions = [
  { label: 'Automatic (from inventory)', value: '' },
  { label: 'Force in stock', value: 'InStock' },
  { label: 'Force out of stock', value: 'OutOfStock' },
  { label: 'Force backordered', value: 'Backordered' }
]

// NMFC freight classes (LTL shipping).
export const freightClassOptions = ['50', '55', '60', '65', '70', '77.5', '85', '92.5', '100', '110', '125', '150', '175', '200', '250', '300', '400', '500']
  .map((c) => ({ label: `Class ${c}`, value: c }))

// FreightView package-type codes (same values the PHP store saved, so migrated data maps 1:1).
export const packageTypeOptions = [
  'Pallets_48x40', 'Pallets_48x48', 'Pallets_60x48', 'Pallets_other', 'Bags', 'Bales', 'Boxes', 'Bundles', 'Carpets',
  'Coils', 'Crates', 'Cylinders', 'Drums', 'Pails', 'Reels', 'Rolls', 'TubesPipes', 'Slipsheets', 'Unit'
].map((t) => ({ label: t.replace('_', ' ').replace('TubesPipes', 'Tubes / pipes'), value: t }))

// Product-attribute display types (transported as enum names). Swatch values carry a colour;
// Custom input has no values at all — the buyer types their own, bounded by the input settings.
export const attributeDisplayTypeOptions = [
  { label: 'Dropdown', value: 'Dropdown' },
  { label: 'Button', value: 'Button' },
  { label: 'Swatch', value: 'Swatch' },
  { label: 'Custom input', value: 'CustomInput' }
]

// What a Custom input attribute accepts on the storefront.
export const attributeInputTypeOptions = [
  { label: 'Text (characters)', value: 'Text' },
  { label: 'Number', value: 'Number' }
]

// ---- Shared enum option catalogs --------------------------------------------
export const productTypeOptions = [
  { label: 'Simple', value: 'Simple' },
  { label: 'Grouped', value: 'Grouped' },
  { label: 'With variants', value: 'WithVariants' },
  { label: 'Downloadable', value: 'Downloadable' },
  { label: 'Gift card', value: 'GiftCard' }
]

export const giftCardTypeOptions = [
  { label: 'Fixed amount', value: 'Fixed' },
  { label: 'Open amount', value: 'OpenAmount' }
]

export const mediaTypeOptions = [
  { label: 'Image', value: 'Image' },
  { label: 'Video', value: 'Video' }
]

export function attributeDisplayTypeLabel (value) {
  const match = attributeDisplayTypeOptions.find((o) => o.value === value)
  return match ? match.label : value || '—'
}

export function productTypeLabel (value) {
  const match = productTypeOptions.find((o) => o.value === value)
  return match ? match.label : value || '—'
}

export default {
  productApi,
  inventoryApi,
  categoryApi,
  manufacturerApi,
  taxCategoryApi,
  productAttributeApi,
  specificationAttributeApi,
  attributeDisplayTypeOptions,
  attributeInputTypeOptions,
  attributeDisplayTypeLabel,
  productTypeOptions,
  giftCardTypeOptions,
  mediaTypeOptions,
  productTypeLabel
}
