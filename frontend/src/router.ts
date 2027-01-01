import { createRouter, createWebHistory } from 'vue-router'
import { watch } from 'vue'
import { useAuthStore } from './stores/auth'
import { useConnectionStore } from './stores/connection'
import AuthView from './views/AuthView.vue'
import MainLayout from './layouts/MainLayout.vue'
import LedgerView from './views/LedgerView.vue'
import CategoriesView from './views/CategoriesView.vue'
import AccountView from './views/AccountView.vue'

export const router = createRouter({
  history: createWebHistory(),
  routes: [
    { path: '/login', name: 'login', component: AuthView, meta: { guest: true } },
    { path: '/register', name: 'register', component: AuthView, meta: { guest: true } },
    {
      path: '/', component: MainLayout, meta: { requiresAuth: true },
      children: [
        { path: '', redirect: { name: 'ledger' } },
        { path: 'ledger', name: 'ledger', component: LedgerView },
        { path: 'categories', name: 'categories', component: CategoriesView },
        { path: 'account', name: 'account', component: AccountView },
      ],
    },
    { path: '/:pathMatch(.*)*', redirect: { name: 'ledger' } },
  ],
})

let watching = false
router.beforeEach(async to => {
  const auth = useAuthStore()
  const connection = useConnectionStore()
  if (!watching) {
    watching = true
    watch(() => auth.authenticated, loggedIn => {
      if (!loggedIn && router.currentRoute.value.meta.requiresAuth) void router.replace({ name: 'login' })
    })
  }
  if (!await connection.initialize(() => auth.initialize(to.name === 'ledger'))) return false
  if (to.meta.requiresAuth && !auth.authenticated) {
    try { await auth.ensureGuest() } catch {
      if (connection.state === 'error') return false
      return { name: 'login' }
    }
  }
  if (to.meta.guest && auth.authenticated && !auth.isGuest) return { name: 'ledger' }
})
