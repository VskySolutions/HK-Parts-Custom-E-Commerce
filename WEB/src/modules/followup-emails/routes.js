/* Followup Emails (PHP Marketing → Followup Emails). Same access as Email Templates. */
export default [
  {
    path: 'followup-emails',
    name: 'followup-emails',
    meta: { title: 'Followup Emails', permissions: ['EmailTemplates.Read'] },
    component: () => import('modules/followup-emails/pages/rules.vue')
  },
  {
    path: 'followup-emails/log',
    name: 'followup-email-log',
    meta: { title: 'Followup Email Log', permissions: ['EmailTemplates.Read'] },
    component: () => import('modules/followup-emails/pages/log.vue')
  }
]
