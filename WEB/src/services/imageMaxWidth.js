/*
 * Settings → Global → Image Default → Max Image Width (PHP Images::imageUpload scaled every uploaded image down to
 * image_max_width at quality 90; 0 = leave images alone).
 *
 * Registered as a request interceptor on the authenticated axios instance: every POST to the media "prepare"
 * step or the storage upload
 * (AppFileUpload, the rich-text editors, product pictures, layout uploads) has its image scaled in the
 * browser before it is sent. JPEG / PNG / WebP only — GIF (animation) and SVG are passed through untouched,
 * as are images already within the limit, and anything the browser cannot decode.
 */
// Upload endpoints whose image is scaled: the media "prepare" step and the generic storage upload.
const UPLOAD_URLS = ['/api/admin/media/prepare', '/api/admin/storage/upload']
const SETTINGS_URL = '/api/admin/media/upload-settings'
const SCALABLE = ['image/jpeg', 'image/png', 'image/webp']

let maxWidthPromise = null

function loadMaxWidth (http) {
  if (!maxWidthPromise) {
    maxWidthPromise = http.get(SETTINGS_URL)
      .then((r) => {
        const data = r.data && r.data.data !== undefined ? r.data.data : r.data
        return Number(data && data.maxImageWidth) || 0
      })
      .catch(() => { maxWidthPromise = null; return 0 })
    // Re-read after a few minutes so a changed setting applies without a reload.
    setTimeout(() => { maxWidthPromise = null }, 5 * 60 * 1000)
  }
  return maxWidthPromise
}

function decode (file) {
  return new Promise((resolve, reject) => {
    const url = URL.createObjectURL(file)
    const img = new Image()
    img.onload = () => { URL.revokeObjectURL(url); resolve(img) }
    img.onerror = () => { URL.revokeObjectURL(url); reject(new Error('decode failed')) }
    img.src = url
  })
}

/** Returns the file scaled to `maxWidth` (same type and name), or the original when no scaling is needed. */
export async function shrinkImageFile (file, maxWidth) {
  if (!maxWidth || !file || !SCALABLE.includes(file.type)) return file
  let img
  try { img = await decode(file) } catch (e) { return file }
  if (!img.naturalWidth || img.naturalWidth <= maxWidth) return file

  const width = Math.round(maxWidth)
  const height = Math.round(img.naturalHeight * (width / img.naturalWidth))
  const canvas = document.createElement('canvas')
  canvas.width = width
  canvas.height = height
  const ctx = canvas.getContext('2d')
  ctx.imageSmoothingQuality = 'high'
  ctx.drawImage(img, 0, 0, width, height)
  const blob = await new Promise((resolve) => canvas.toBlob(resolve, file.type, 0.9))
  if (!blob) return file
  return new File([blob], file.name, { type: file.type, lastModified: Date.now() })
}

/** axios request interceptor factory for the authenticated instance. */
export function createImageMaxWidthInterceptor (http) {
  return async function imageMaxWidth (config) {
    const url = (config.url || '').split('?')[0]
    if ((config.method || '').toLowerCase() !== 'post' || !UPLOAD_URLS.some((u) => url.endsWith(u))) return config
    if (typeof FormData === 'undefined' || !(config.data instanceof FormData)) return config
    const file = config.data.get('file')
    if (!(file instanceof File) || !SCALABLE.includes(file.type)) return config

    const maxWidth = await loadMaxWidth(http)
    const scaled = await shrinkImageFile(file, maxWidth)
    if (scaled !== file) config.data.set('file', scaled, scaled.name)
    return config
  }
}
