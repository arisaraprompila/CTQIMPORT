<template>
  <aside class="w-64 bg-sidebar min-h-screen flex flex-col">
    <!-- Logo -->
    <div class="p-6">
      <div class="flex items-center gap-3">
        <div class="w-10 h-10 bg-primary-500 rounded-lg flex items-center justify-center">
          <svg class="w-6 h-6 text-white" viewBox="0 0 24 24" fill="currentColor">
            <path d="M12 2L2 7l10 5 10-5-10-5zM2 17l10 5 10-5M2 12l10 5 10-5"/>
          </svg>
        </div>
        <div>
          <h1 class="text-white font-bold text-lg">CTQ Portal</h1>
          <p class="text-gray-400 text-xs">Risk Assessment</p>
        </div>
      </div>
    </div>

    <!-- Navigation -->
    <nav class="flex-1 px-4">
      <router-link
        to="/dashboard"
        class="flex items-center gap-3 px-4 py-3 rounded-lg mb-2 transition-colors"
        :class="isActive('/dashboard') ? 'bg-white/10 text-white' : 'text-gray-400 hover:bg-white/5 hover:text-white'"
      >
        <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 19v-6a2 2 0 00-2-2H5a2 2 0 00-2 2v6a2 2 0 002 2h2a2 2 0 002-2zm0 0V9a2 2 0 012-2h2a2 2 0 012 2v10m-6 0a2 2 0 002 2h2a2 2 0 002-2m0 0V5a2 2 0 012-2h2a2 2 0 012 2v14a2 2 0 01-2 2h-2a2 2 0 01-2-2z"/>
        </svg>
        <span class="font-medium">Risk Dashboard</span>
      </router-link>

      <router-link
        to="/history"
        class="flex items-center gap-3 px-4 py-3 rounded-lg mb-2 transition-colors"
        :class="isActive('/history') ? 'bg-white/10 text-white' : 'text-gray-400 hover:bg-white/5 hover:text-white'"
      >
        <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z"/>
        </svg>
        <span class="font-medium">Upload History</span>
      </router-link>

      <!-- Logout Button -->
      <button
        @click="showLogoutConfirm = true"
        class="w-full flex items-center gap-3 px-4 py-3 rounded-lg mb-2 text-gray-400 hover:bg-red-500/20 hover:text-red-400 transition-colors"
      >
        <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M17 16l4-4m0 0l-4-4m4 4H7m6 4v1a3 3 0 01-3 3H6a3 3 0 01-3-3V7a3 3 0 013-3h4a3 3 0 013 3v1"/>
        </svg>
        <span class="font-medium">Logout</span>
      </button>
    </nav>

    <!-- User Info -->
    <div class="p-4 border-t border-white/10">
      <div class="flex items-center gap-3 px-4 py-3">
        <div class="w-10 h-10 bg-primary-500 rounded-full flex items-center justify-center">
          <span class="text-white font-medium text-sm">{{ userInitial }}</span>
        </div>
        <div class="flex-1 min-w-0">
          <p class="text-white text-sm font-medium truncate">{{ userName }}</p>
          <p class="text-gray-400 text-xs truncate">{{ userEmail }}</p>
        </div>
      </div>
    </div>

    <!-- Logout Confirmation Dialog -->
    <Teleport to="body">
      <div v-if="showLogoutConfirm" class="fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center z-50">
        <div class="bg-white rounded-xl shadow-2xl p-6 w-full max-w-sm mx-4">
          <div class="flex items-center gap-4 mb-4">
            <div class="w-12 h-12 bg-red-100 rounded-full flex items-center justify-center flex-shrink-0">
              <svg class="w-6 h-6 text-red-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M17 16l4-4m0 0l-4-4m4 4H7m6 4v1a3 3 0 01-3 3H6a3 3 0 01-3-3V7a3 3 0 013-3h4a3 3 0 013 3v1"/>
              </svg>
            </div>
            <div>
              <h3 class="text-lg font-semibold text-gray-900">Confirm Logout</h3>
              <p class="text-gray-500 text-sm">Are you sure you want to logout?</p>
            </div>
          </div>

          <div class="flex gap-3">
            <button
              @click="showLogoutConfirm = false"
              class="flex-1 px-4 py-2 border border-gray-300 rounded-lg text-gray-700 hover:bg-gray-50 transition"
            >
              Cancel
            </button>
            <button
              @click="handleLogout"
              class="flex-1 px-4 py-2 bg-red-600 text-white rounded-lg hover:bg-red-700 transition"
            >
              Logout
            </button>
          </div>
        </div>
      </div>
    </Teleport>
  </aside>
</template>

<script setup>
import { ref, computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'

const route = useRoute()
const router = useRouter()

const showLogoutConfirm = ref(false)

const isActive = (path) => route.path === path

const userData = computed(() => {
  try {
    return JSON.parse(localStorage.getItem('user') || '{}')
  } catch {
    return {}
  }
})

const userInitial = computed(() => {
  const name = userData.value.fullName || userData.value.username || ''
  return name.charAt(0).toUpperCase() || 'U'
})

const userName = computed(() => {
  return userData.value.fullName || userData.value.username || 'User'
})

const userEmail = computed(() => {
  return userData.value.email || 'No email'
})

const handleLogout = () => {
  localStorage.removeItem('token')
  localStorage.removeItem('user')
  showLogoutConfirm.value = false
  router.push('/login')
}
</script>
