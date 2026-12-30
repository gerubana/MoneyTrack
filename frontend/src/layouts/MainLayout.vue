<script setup lang="ts">
import { useAuthStore } from '../stores/auth'
import { useLocaleStore } from '../stores/locale'
import { matAccountCircle, matCategory, matReceiptLong, matSync } from '@quasar/extras/material-icons'
const auth = useAuthStore()
const locale = useLocaleStore()
</script>

<template>
  <q-layout view="hHh Lpr fFf" class="app-layout">
    <q-header bordered class="bg-white text-dark">
      <q-toolbar class="app-toolbar">
        <q-toolbar-title class="brand"><span class="brand-icon">M</span> MoneyTrack</q-toolbar-title>
        <q-btn v-if="auth.isGuest" flat color="primary" :icon="matSync" round :aria-label="locale.t('auth.sync')" :to="{name:'account'}"/>
        <q-btn v-else flat round color="primary" :icon="matAccountCircle" :aria-label="locale.t('nav.profile')" :to="{name:'account'}"/>
      </q-toolbar>
    </q-header>
    <q-page-container>
      <q-page :key="auth.user?.id" class="main app-content"><router-view /></q-page>
    </q-page-container>
    <q-footer bordered class="bg-white text-dark">
      <q-tabs class="app-tabs" active-color="primary" indicator-color="primary" align="justify" no-caps>
        <q-route-tab :to="{name:'ledger'}" :icon="matReceiptLong" :label="locale.t('nav.ledger')" exact/>
        <q-route-tab :to="{name:'categories'}" :icon="matCategory" :label="locale.t('nav.categories')" exact/>
        <q-route-tab :to="{name:'account'}" :icon="matAccountCircle" :label="locale.t('nav.profile')" exact/>
      </q-tabs>
    </q-footer>
  </q-layout>
</template>
