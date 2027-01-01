import { matCategory, matRestaurant, matFastfood, matLocalCafe, matLocalBar, matLocalGroceryStore, matShoppingCart, matShoppingBag, matDirectionsCar, matDirectionsBus, matTrain, matLocalGasStation, matFlight, matHotel, matHome, matApartment, matBolt, matWaterDrop, matWifi, matPhoneAndroid, matMedicalServices, matMedication, matFitnessCenter, matSportsEsports, matMovie, matMusicNote, matBook, matSchool, matWork, matPayments, matAccountBalance, matSavings, matCreditCard, matAttachMoney, matRedeem, matCardGiftcard, matPets, matChildCare, matCheckroom, matSpa, matContentCut, matBuild, matComputer, matCameraAlt, matLocalFlorist, matCelebration, matBeachAccess, matDirectionsBike, matLocalTaxi, matVolunteerActivism } from '@quasar/extras/material-icons'

export const categoryIcons = {
  category: matCategory,
  restaurant: matRestaurant,
  fastfood: matFastfood,
  local_cafe: matLocalCafe,
  local_bar: matLocalBar,
  local_grocery_store: matLocalGroceryStore,
  shopping_cart: matShoppingCart,
  shopping_bag: matShoppingBag,
  directions_car: matDirectionsCar,
  directions_bus: matDirectionsBus,
  train: matTrain,
  local_gas_station: matLocalGasStation,
  flight: matFlight,
  hotel: matHotel,
  home: matHome,
  apartment: matApartment,
  bolt: matBolt,
  water_drop: matWaterDrop,
  wifi: matWifi,
  phone_android: matPhoneAndroid,
  medical_services: matMedicalServices,
  medication: matMedication,
  fitness_center: matFitnessCenter,
  sports_esports: matSportsEsports,
  movie: matMovie,
  music_note: matMusicNote,
  book: matBook,
  school: matSchool,
  work: matWork,
  payments: matPayments,
  account_balance: matAccountBalance,
  savings: matSavings,
  credit_card: matCreditCard,
  attach_money: matAttachMoney,
  redeem: matRedeem,
  card_giftcard: matCardGiftcard,
  pets: matPets,
  child_care: matChildCare,
  checkroom: matCheckroom,
  spa: matSpa,
  content_cut: matContentCut,
  build: matBuild,
  computer: matComputer,
  camera_alt: matCameraAlt,
  local_florist: matLocalFlorist,
  celebration: matCelebration,
  beach_access: matBeachAccess,
  directions_bike: matDirectionsBike,
  local_taxi: matLocalTaxi,
  volunteer_activism: matVolunteerActivism,
} as const

export function categoryIcon(name: string) {
  return categoryIcons[name as keyof typeof categoryIcons] ?? categoryIcons.category
}

const iconTones = ['coral', 'indigo', 'mint', 'amber', 'sky', 'orchid'] as const

// The same category icon keeps its color across the ledger and category picker.
export function categoryTone(name: string) {
  const index = Object.keys(categoryIcons).indexOf(name)
  return 'tone-' + iconTones[Math.max(0, index) % iconTones.length]
}