<script setup lang="ts">
import { matRefresh, matCloudOff } from '@quasar/extras/material-icons'
import { useConnectionStore } from './stores/connection'
import { useLocaleStore } from './stores/locale'
import { onMounted, onUnmounted } from 'vue'

const connection = useConnectionStore()
const { t } = useLocaleStore()
function reconnect() { window.location.reload() }
onMounted(() => window.addEventListener('offline', connection.fail))
onUnmounted(() => window.removeEventListener('offline', connection.fail))
</script>

<template>
  <router-view v-if="connection.state === 'ready'" />
  <main v-else class="connection-screen flex flex-center q-pa-lg">
    <q-card flat bordered class="connection-card text-center q-pa-lg">
      <div class="brand justify-center q-mb-lg"><span class="brand-icon">M</span> MoneyTrack</div>
      <div v-if="connection.state === 'starting'" role="status" data-testid="connection-loading" aria-live="polite">
        <q-spinner color="primary" size="42px" class="q-mb-md" />
        <h2>{{ t('connection.starting') }}</h2>
        <p class="muted q-mt-sm">{{ t('connection.wait') }}</p>
      </div>
      <div v-else role="alert" data-testid="connection-error">
        <q-icon :name="matCloudOff" size="42px" color="negative" class="q-mb-md" />
        <h2>{{ t('connection.failed') }}</h2>
        <p class="muted q-mt-sm">{{ t('connection.retryHint') }}</p>
        <q-btn color="primary" unelevated round class="q-mt-lg" :icon="matRefresh" :aria-label="t('connection.retry')" @click="reconnect"><q-tooltip>{{ t('connection.retry') }}</q-tooltip></q-btn>
      </div>
    </q-card>
  </main>
</template>
