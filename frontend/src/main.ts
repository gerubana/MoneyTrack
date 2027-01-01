import { createApp } from 'vue'
import { createPinia } from 'pinia'
import {
  Quasar, QBanner, QBadge, QBtn, QCard, QCardActions, QCardSection,
  QDialog, QFooter, QForm, QHeader, QInput, QItem, QItemLabel, QItemSection,
  QLayout, QList, QPage, QPageContainer, QRouteTab, QSelect, QSpinner, QTabs,
  QToolbar, QToolbarTitle, QIcon, QTooltip, QDate, QPopupProxy, QSlideTransition, QInfiniteScroll, ClosePopup,
} from 'quasar'
import svgMaterialIcons from 'quasar/icon-set/svg-material-icons'
import 'quasar/dist/quasar.css'
import './styles/main.scss'
import App from './App.vue'
import { router } from './router'

createApp(App).use(createPinia()).use(router).use(Quasar, {
  iconSet: svgMaterialIcons,
  config: {
    brand: { primary: '#5260ce', secondary: '#66708e', positive: '#087e68', negative: '#c64b49' },
  },
  directives: { ClosePopup },
  components: {
    QBanner, QBadge, QBtn, QCard, QCardActions, QCardSection, QDialog,
    QFooter, QForm, QHeader, QInput, QItem, QItemLabel, QItemSection, QLayout,
    QList, QPage, QPageContainer, QRouteTab, QSelect, QSpinner, QTabs, QToolbar, QToolbarTitle, QIcon, QTooltip, QDate, QPopupProxy, QSlideTransition, QInfiniteScroll,
  },
}).mount('#app')
