<template>
  <Layout>
    <div class="p-8">
      <!-- Header -->
      <div class="flex items-center justify-between mb-8">
        <div>
          <h1 class="text-2xl font-bold text-gray-900">Risk Dashboard</h1>
          <p class="text-gray-500 mt-1">Overview of product quality risks and compliance status.</p>
        </div>
        <div class="flex gap-3">
          <button
            @click="exportCSV"
            class="flex items-center gap-2 px-4 py-2 border border-gray-300 rounded-lg text-gray-700 hover:bg-gray-50 transition"
          >
            <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 16v1a3 3 0 003 3h10a3 3 0 003-3v-1m-4-4l-4 4m0 0l-4-4m4 4V4"/>
            </svg>
            Export CSV
          </button>
          <router-link
            to="/import"
            class="flex items-center gap-2 px-4 py-2 bg-primary-600 text-white rounded-lg hover:bg-primary-700 transition"
          >
            <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 16v1a3 3 0 003 3h10a3 3 0 003-3v-1m-4-8l-4-4m0 0L8 8m4-4v12"/>
            </svg>
            Import Data
          </router-link>
        </div>
      </div>

      <!-- Summary Cards -->
      <div class="grid grid-cols-4 gap-6 mb-8">
        <div class="bg-white rounded-xl p-6 shadow-sm border border-gray-100">
          <div class="flex items-center justify-between">
            <div>
              <p class="text-gray-500 text-sm font-medium">TOTAL</p>
              <p class="text-3xl font-bold text-gray-900 mt-1">{{ summary.total }}</p>
            </div>
            <div class="w-12 h-12 bg-gray-100 rounded-lg flex items-center justify-center">
              <svg class="w-6 h-6 text-gray-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2"/>
              </svg>
            </div>
          </div>
        </div>

        <div class="bg-white rounded-xl p-6 shadow-sm border border-gray-100">
          <div class="flex items-center justify-between">
            <div>
              <p class="text-gray-500 text-sm font-medium">HIGH RISK LEVEL</p>
              <p class="text-3xl font-bold text-red-600 mt-1">{{ summary.highRisk }}</p>
            </div>
            <div class="w-12 h-12 bg-red-100 rounded-lg flex items-center justify-center">
              <svg class="w-6 h-6 text-red-600" fill="currentColor" viewBox="0 0 24 24">
                <path d="M12 2L2 22h20L12 2zm0 4l7.5 14h-15L12 6zm-1 5v4h2v-4h-2zm0 6v2h2v-2h-2z"/>
              </svg>
            </div>
          </div>
        </div>

        <div class="bg-white rounded-xl p-6 shadow-sm border border-gray-100">
          <div class="flex items-center justify-between">
            <div>
              <p class="text-gray-500 text-sm font-medium">MEDIUM RISK LEVEL</p>
              <p class="text-3xl font-bold text-orange-500 mt-1">{{ summary.mediumRisk }}</p>
            </div>
            <div class="w-12 h-12 bg-orange-100 rounded-lg flex items-center justify-center">
              <svg class="w-6 h-6 text-orange-500" fill="currentColor" viewBox="0 0 24 24">
                <circle cx="12" cy="12" r="10"/>
              </svg>
            </div>
          </div>
        </div>

        <div class="bg-white rounded-xl p-6 shadow-sm border border-gray-100">
          <div class="flex items-center justify-between">
            <div>
              <p class="text-gray-500 text-sm font-medium">LOW RISK LEVEL</p>
              <p class="text-3xl font-bold text-green-600 mt-1">{{ summary.lowRisk }}</p>
            </div>
            <div class="w-12 h-12 bg-green-100 rounded-lg flex items-center justify-center">
              <svg class="w-6 h-6 text-green-600" fill="currentColor" viewBox="0 0 24 24">
                <path d="M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm-2 15l-5-5 1.41-1.41L10 14.17l7.59-7.59L19 8l-9 9z"/>
              </svg>
            </div>
          </div>
        </div>
      </div>

      <!-- Data Table -->
      <div class="bg-white rounded-xl shadow-sm border border-gray-100 overflow-hidden">
        <!-- Filters -->
        <div class="p-4 border-b border-gray-100 grid grid-cols-8 gap-3">
          <input
            v-model="filters.status"
            type="text"
            placeholder="Filter Status..."
            class="px-3 py-2 border border-gray-200 rounded-lg text-sm focus:ring-2 focus:ring-primary-500 focus:border-transparent outline-none"
          />
          <input
            v-model="filters.scpr"
            type="text"
            placeholder="Filter SCPR (Y/N)..."
            class="px-3 py-2 border border-gray-200 rounded-lg text-sm focus:ring-2 focus:ring-primary-500 focus:border-transparent outline-none"
          />
          <input
            v-model="filters.ctqRiskLevel"
            type="text"
            placeholder="Filter CTQ Risk Level..."
            class="px-3 py-2 border border-gray-200 rounded-lg text-sm focus:ring-2 focus:ring-primary-500 focus:border-transparent outline-none"
          />
          <input
            v-model="filters.article"
            type="text"
            placeholder="Filter Article#..."
            class="px-3 py-2 border border-gray-200 rounded-lg text-sm focus:ring-2 focus:ring-primary-500 focus:border-transparent outline-none"
          />
          <input
            v-model="filters.modelName"
            type="text"
            placeholder="Filter Model Name..."
            class="px-3 py-2 border border-gray-200 rounded-lg text-sm focus:ring-2 focus:ring-primary-500 focus:border-transparent outline-none"
          />
          <input
            v-model="filters.season"
            type="text"
            placeholder="Filter Season..."
            class="px-3 py-2 border border-gray-200 rounded-lg text-sm focus:ring-2 focus:ring-primary-500 focus:border-transparent outline-none"
          />
          <input
            v-model="filters.factory"
            type="text"
            placeholder="Filter Dev Factory Name..."
            class="px-3 py-2 border border-gray-200 rounded-lg text-sm focus:ring-2 focus:ring-primary-500 focus:border-transparent outline-none col-span-2"
          />
        </div>

        <!-- Table -->
        <div class="overflow-x-auto">
          <table class="w-full">
            <thead class="bg-gray-50">
              <tr>
                <th class="px-4 py-3 text-left text-xs font-semibold text-gray-600 uppercase tracking-wider">Status</th>
                <th class="px-4 py-3 text-left text-xs font-semibold text-gray-600 uppercase tracking-wider">SCPR (Y/N)</th>
                <th class="px-4 py-3 text-left text-xs font-semibold text-gray-600 uppercase tracking-wider">CTQ Risk Level</th>
                <th class="px-4 py-3 text-left text-xs font-semibold text-gray-600 uppercase tracking-wider">Article#</th>
                <th class="px-4 py-3 text-left text-xs font-semibold text-gray-600 uppercase tracking-wider">Model Name Short</th>
                <th class="px-4 py-3 text-left text-xs font-semibold text-gray-600 uppercase tracking-wider">Season</th>
                <th class="px-4 py-3 text-left text-xs font-semibold text-gray-600 uppercase tracking-wider">Dev Factory Name</th>
                <th class="px-4 py-3 text-left text-xs font-semibold text-gray-600 uppercase tracking-wider">Retail Intro Date</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-gray-100">
              <tr v-for="item in filteredData" :key="item.ctqId" class="hover:bg-gray-50">
                <td class="px-4 py-4">
                  <span class="px-3 py-1 bg-blue-100 text-blue-700 rounded-full text-xs font-medium">
                    {{ item.ctqStatus }}
                  </span>
                </td>
                <td class="px-4 py-4 text-gray-700">{{ item.scprFlag }}</td>
                <td class="px-4 py-4">
                  <span
                    class="px-3 py-1 rounded-full text-xs font-medium"
                    :class="getRiskLevelClass(item.ctqRiskLevel)"
                  >
                    {{ item.ctqRiskLevel }}
                  </span>
                </td>
                <td class="px-4 py-4 text-gray-700">{{ item.articleNo }}</td>
                <td class="px-4 py-4 text-gray-700">{{ item.modelNameShort }}</td>
                <td class="px-4 py-4 text-gray-700">{{ item.season }}</td>
                <td class="px-4 py-4 text-primary-600">{{ item.devFactoryName }}</td>
                <td class="px-4 py-4 text-gray-700">{{ formatDate(item.retailIntroDate) }}</td>
              </tr>
              <tr v-if="filteredData.length === 0">
                <td colspan="8" class="px-4 py-8 text-center text-gray-500">
                  No data available. Import data to get started.
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </div>
    </div>
  </Layout>
</template>

<script setup>
import { ref, reactive, computed, onMounted } from 'vue'
import api from '../services/api'
import Layout from '../components/Layout.vue'

const data = ref([])
const summary = ref({ total: 0, highRisk: 0, mediumRisk: 0, lowRisk: 0 })
const loading = ref(false)

const filters = reactive({
  status: '',
  scpr: '',
  ctqRiskLevel: '',
  article: '',
  modelName: '',
  season: '',
  factory: ''
})

const filteredData = computed(() => {
  return data.value.filter(item => {
    return (
      (!filters.status || item.ctqStatus?.toLowerCase().includes(filters.status.toLowerCase())) &&
      (!filters.scpr || item.scprFlag?.toLowerCase().includes(filters.scpr.toLowerCase())) &&
      (!filters.ctqRiskLevel || item.ctqRiskLevel?.toLowerCase().includes(filters.ctqRiskLevel.toLowerCase())) &&
      (!filters.article || item.articleNo?.toLowerCase().includes(filters.article.toLowerCase())) &&
      (!filters.modelName || item.modelNameShort?.toLowerCase().includes(filters.modelName.toLowerCase())) &&
      (!filters.season || item.season?.toLowerCase().includes(filters.season.toLowerCase())) &&
      (!filters.factory || item.devFactoryName?.toLowerCase().includes(filters.factory.toLowerCase()))
    )
  })
})

const getRiskLevelClass = (level) => {
  switch (level?.toUpperCase()) {
    case 'HIGH':
      return 'bg-red-100 text-red-700'
    case 'MEDIUM':
      return 'bg-orange-100 text-orange-700'
    case 'LOW':
      return 'bg-green-100 text-green-700'
    default:
      return 'bg-gray-100 text-gray-700'
  }
}

const formatDate = (dateString) => {
  if (!dateString) return '-'
  const date = new Date(dateString)
  return date.toLocaleDateString('en-US', {
    year: 'numeric',
    month: 'short',
    day: 'numeric'
  })
}

const fetchData = async () => {
  loading.value = true
  try {
    const [risksResponse, summaryResponse] = await Promise.all([
      api.get('/api/ctq/risks'),
      api.get('/api/ctq/summary')
    ])
    data.value = risksResponse.data
    summary.value = summaryResponse.data
  } catch (err) {
    console.error('Failed to fetch data:', err)
    // Demo data for testing
    data.value = [
      { ctqId: 1, ctqStatus: 'ADD NEW', scprFlag: 'YES', ctqRiskLevel: 'MEDIUM', articleNo: 'ART-1000', modelNameShort: 'MODEL-A', season: 'FW2026', devFactoryName: 'THONG THAI TEXTILE COMPANY', retailIntroDate: '2026-01-15' },
      { ctqId: 2, ctqStatus: 'ADD NEW', scprFlag: 'YES', ctqRiskLevel: 'HIGH', articleNo: 'ART-1001', modelNameShort: 'MODEL-B', season: 'FW2026', devFactoryName: 'THONG THAI TEXTILE COMPANY', retailIntroDate: '2026-01-15' },
      { ctqId: 3, ctqStatus: 'ADD NEW', scprFlag: 'YES', ctqRiskLevel: 'LOW', articleNo: 'ART-1002', modelNameShort: 'MODEL-C', season: 'FW2026', devFactoryName: 'THONG THAI TEXTILE COMPANY', retailIntroDate: '2026-01-15' },
      { ctqId: 4, ctqStatus: 'ADD NEW', scprFlag: 'YES', ctqRiskLevel: 'MEDIUM', articleNo: 'ART-1003', modelNameShort: 'MODEL-D', season: 'FW2026', devFactoryName: 'THONG THAI TEXTILE COMPANY', retailIntroDate: '2026-01-15' },
      { ctqId: 5, ctqStatus: 'ADD NEW', scprFlag: 'YES', ctqRiskLevel: 'MEDIUM', articleNo: 'ART-1004', modelNameShort: 'MODEL-E', season: 'FW2026', devFactoryName: 'THONG THAI TEXTILE COMPANY', retailIntroDate: '2026-01-15' },
    ]
    summary.value = { total: 5, highRisk: 1, mediumRisk: 3, lowRisk: 1 }
  } finally {
    loading.value = false
  }
}

const exportCSV = () => {
  const headers = ['Status', 'SCPR', 'CTQ Risk Level', 'Article#', 'Model Name Short', 'Season', 'Dev Factory Name', 'Retail Intro Date']
  const rows = filteredData.value.map(item => [
    item.ctqStatus,
    item.scprFlag,
    item.ctqRiskLevel,
    item.articleNo,
    item.modelNameShort,
    item.season,
    item.devFactoryName,
    item.retailIntroDate
  ])

  const csvContent = [headers.join(','), ...rows.map(row => row.join(','))].join('\n')
  const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' })
  const link = document.createElement('a')
  link.href = URL.createObjectURL(blob)
  link.download = `ctq_risk_data_${new Date().toISOString().split('T')[0]}.csv`
  link.click()
}

onMounted(() => {
  fetchData()
})
</script>
