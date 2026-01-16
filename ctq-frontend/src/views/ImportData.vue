<template>
  <Layout>
    <div class="p-8">
      <!-- Header -->
      <div class="mb-8">
        <router-link
          to="/dashboard"
          class="inline-flex items-center gap-2 text-gray-500 hover:text-gray-700 mb-4 transition"
        >
          <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M10 19l-7-7m0 0l7-7m-7 7h18"/>
          </svg>
          Back to Dashboard
        </router-link>
        <h1 class="text-2xl font-bold text-gray-900">Import Data</h1>
        <p class="text-gray-500 mt-1">Upload and verify your data before saving. (All rows shown)</p>
      </div>

      <!-- Upload Zone -->
      <div class="bg-white rounded-xl shadow-sm border border-gray-100 p-8">
        <div
          @dragover.prevent="dragover = true"
          @dragleave.prevent="dragover = false"
          @drop.prevent="handleDrop"
          @click="triggerFileInput"
          class="border-2 border-dashed rounded-xl p-16 text-center cursor-pointer transition-all"
          :class="dragover ? 'border-primary-500 bg-primary-50' : 'border-gray-200 hover:border-primary-300 hover:bg-gray-50'"
        >
          <div class="flex flex-col items-center">
            <div class="w-16 h-16 bg-primary-100 rounded-full flex items-center justify-center mb-4">
              <svg class="w-8 h-8 text-primary-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M7 16a4 4 0 01-.88-7.903A5 5 0 1115.9 6L16 6a5 5 0 011 9.9M15 13l-3-3m0 0l-3 3m3-3v12"/>
              </svg>
            </div>
            <p class="text-lg font-medium text-gray-700">Click to upload or drag and drop</p>
            <p class="text-gray-500 text-sm mt-2">Supports .csv, .xlsx, .xls</p>
          </div>
          <input
            ref="fileInput"
            type="file"
            accept=".csv,.xlsx,.xls"
            @change="handleFileSelect"
            class="hidden"
          />
        </div>

        <!-- Selected File Info -->
        <div v-if="selectedFile" class="mt-6 p-4 bg-gray-50 rounded-lg">
          <div class="flex items-center justify-between">
            <div class="flex items-center gap-3">
              <div class="w-10 h-10 bg-green-100 rounded-lg flex items-center justify-center">
                <svg class="w-5 h-5 text-green-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z"/>
                </svg>
              </div>
              <div>
                <p class="font-medium text-gray-700">{{ selectedFile.name }}</p>
                <p class="text-sm text-gray-500">{{ formatFileSize(selectedFile.size) }}</p>
              </div>
            </div>
            <button
              @click.stop="removeFile"
              class="p-2 text-gray-400 hover:text-red-500 transition"
            >
              <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12"/>
              </svg>
            </button>
          </div>
        </div>

        <!-- Preview Button for Excel files -->
        <div v-if="selectedFile && !previewData.length && isExcelFile" class="mt-6 flex justify-center">
          <button
            @click="previewExcelFile"
            :disabled="loadingPreview"
            class="px-6 py-3 bg-blue-600 text-white rounded-lg hover:bg-blue-700 transition flex items-center gap-2 disabled:opacity-50"
          >
            <svg v-if="loadingPreview" class="animate-spin w-5 h-5" fill="none" viewBox="0 0 24 24">
              <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle>
              <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
            </svg>
            <svg v-else class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15 12a3 3 0 11-6 0 3 3 0 016 0z"/>
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M2.458 12C3.732 7.943 7.523 5 12 5c4.478 0 8.268 2.943 9.542 7-1.274 4.057-5.064 7-9.542 7-4.477 0-8.268-2.943-9.542-7z"/>
            </svg>
            {{ loadingPreview ? 'Loading Preview...' : 'Preview Excel' }}
          </button>
        </div>

        <!-- Preview Table -->
        <div v-if="previewData.length > 0" class="mt-6">
          <div class="flex items-center justify-between mb-4">
            <h3 class="text-lg font-semibold text-gray-900">Preview Data ({{ previewData.length }} rows)</h3>
            <button
              @click="closePreview"
              class="text-gray-500 hover:text-gray-700 text-sm flex items-center gap-1"
            >
              <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12"/>
              </svg>
              Close Preview
            </button>
          </div>
          <div class="overflow-auto border border-gray-200 rounded-lg" style="max-height: 500px;">
            <table class="w-full">
              <thead class="bg-gray-50 sticky top-0 z-10">
                <tr>
                  <th class="px-4 py-3 text-left text-xs font-semibold text-gray-600 uppercase tracking-wider bg-gray-50">#</th>
                  <th v-for="header in previewHeaders" :key="header" class="px-4 py-3 text-left text-xs font-semibold text-gray-600 uppercase tracking-wider whitespace-nowrap bg-gray-50">
                    {{ header }}
                  </th>
                </tr>
              </thead>
              <tbody class="divide-y divide-gray-100">
                <tr v-for="(row, index) in previewData" :key="index" class="hover:bg-gray-50">
                  <td class="px-4 py-3 text-sm text-gray-500">{{ index + 1 }}</td>
                  <td v-for="header in previewHeaders" :key="header" class="px-4 py-3 text-sm text-gray-700 whitespace-nowrap">
                    {{ row[header] }}
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
          <p class="text-sm text-gray-500 mt-2">
            Showing all {{ previewData.length }} rows
          </p>
        </div>

        <!-- Action Buttons -->
        <div v-if="selectedFile" class="mt-6 flex justify-end gap-3">
          <button
            @click="removeFile"
            class="px-6 py-2 border border-gray-300 rounded-lg text-gray-700 hover:bg-gray-50 transition"
          >
            Cancel
          </button>
          <button
            @click="showConfirmDialog"
            :disabled="uploading"
            class="px-6 py-2 bg-primary-600 text-white rounded-lg hover:bg-primary-700 transition flex items-center gap-2 disabled:opacity-50"
          >
            <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 16v1a3 3 0 003 3h10a3 3 0 003-3v-1m-4-8l-4-4m0 0L8 8m4-4v12"/>
            </svg>
            Upload & Save
          </button>
        </div>

        <!-- Success/Error Message -->
        <div v-if="message" class="mt-6 p-4 rounded-lg" :class="messageType === 'success' ? 'bg-green-50 text-green-700' : 'bg-red-50 text-red-700'">
          {{ message }}
        </div>
      </div>
    </div>

    <!-- Confirmation Dialog -->
    <div v-if="showConfirm" class="fixed inset-0 bg-black bg-opacity-50 flex items-center justify-center z-50">
      <div class="bg-white rounded-xl shadow-2xl p-6 w-full max-w-md mx-4">
        <div class="flex items-center gap-4 mb-4">
          <div class="w-12 h-12 bg-yellow-100 rounded-full flex items-center justify-center flex-shrink-0">
            <svg class="w-6 h-6 text-yellow-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z"/>
            </svg>
          </div>
          <div>
            <h3 class="text-lg font-semibold text-gray-900">Confirm Upload</h3>
            <p class="text-gray-500 text-sm">Are you sure you want to upload this file?</p>
          </div>
        </div>

        <div class="bg-gray-50 rounded-lg p-4 mb-6">
          <div class="flex items-center gap-3">
            <svg class="w-8 h-8 text-green-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z"/>
            </svg>
            <div>
              <p class="font-medium text-gray-700">{{ selectedFile?.name }}</p>
              <p class="text-sm text-gray-500">{{ formatFileSize(selectedFile?.size || 0) }} | {{ previewData.length || 'Unknown' }} rows</p>
            </div>
          </div>
        </div>

        <div class="flex gap-3">
          <button
            @click="cancelUpload"
            class="flex-1 px-4 py-2 border border-gray-300 rounded-lg text-gray-700 hover:bg-gray-50 transition"
          >
            Cancel
          </button>
          <button
            @click="confirmUpload"
            :disabled="uploading"
            class="flex-1 px-4 py-2 bg-primary-600 text-white rounded-lg hover:bg-primary-700 transition flex items-center justify-center gap-2 disabled:opacity-50"
          >
            <svg v-if="uploading" class="animate-spin w-5 h-5" fill="none" viewBox="0 0 24 24">
              <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle>
              <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
            </svg>
            {{ uploading ? 'Uploading...' : 'Confirm Upload' }}
          </button>
        </div>
      </div>
    </div>
  </Layout>
</template>

<script setup>
import { ref, computed } from 'vue'
import { useRouter } from 'vue-router'
import api from '../services/api'
import Layout from '../components/Layout.vue'

const router = useRouter()

const fileInput = ref(null)
const selectedFile = ref(null)
const dragover = ref(false)
const uploading = ref(false)
const loadingPreview = ref(false)
const message = ref('')
const messageType = ref('')
const previewData = ref([])
const previewHeaders = ref([])
const showConfirm = ref(false)

const isExcelFile = computed(() => {
  if (!selectedFile.value) return false
  const ext = selectedFile.value.name.split('.').pop().toLowerCase()
  return ['xlsx', 'xls'].includes(ext)
})

const triggerFileInput = () => {
  fileInput.value?.click()
}

const handleFileSelect = (event) => {
  const file = event.target.files?.[0]
  if (file) {
    processFile(file)
  }
}

const handleDrop = (event) => {
  dragover.value = false
  const file = event.dataTransfer.files?.[0]
  if (file) {
    processFile(file)
  }
}

const processFile = (file) => {
  const validTypes = ['.csv', '.xlsx', '.xls']
  const fileExtension = '.' + file.name.split('.').pop().toLowerCase()

  if (!validTypes.includes(fileExtension)) {
    message.value = 'Invalid file type. Please upload .csv, .xlsx, or .xls files.'
    messageType.value = 'error'
    return
  }

  selectedFile.value = file
  message.value = ''
  previewData.value = []
  previewHeaders.value = []

  // Auto preview for CSV files
  if (file.name.endsWith('.csv')) {
    parseCSVForPreview(file)
  }
}

const parseCSVForPreview = async (file) => {
  const text = await file.text()
  const lines = text.split('\n').filter(line => line.trim())
  if (lines.length > 0) {
    previewHeaders.value = lines[0].split(',').map(h => h.trim().replace(/"/g, ''))
    previewData.value = lines.slice(1).map(line => {
      const values = line.split(',').map(v => v.trim().replace(/"/g, ''))
      const row = {}
      previewHeaders.value.forEach((header, index) => {
        row[header] = values[index] || ''
      })
      return row
    })
  }
}

const previewExcelFile = async () => {
  if (!selectedFile.value) return

  loadingPreview.value = true
  message.value = ''

  const formData = new FormData()
  formData.append('file', selectedFile.value)

  try {
    const response = await api.post('/api/ctq/preview', formData, {
      headers: {
        'Content-Type': 'multipart/form-data'
      }
    })

    if (response.data.headers && response.data.rows) {
      previewHeaders.value = response.data.headers
      previewData.value = response.data.rows
    }
  } catch (err) {
    message.value = err.response?.data?.message || 'Failed to preview file.'
    messageType.value = 'error'
  } finally {
    loadingPreview.value = false
  }
}

const closePreview = () => {
  previewData.value = []
  previewHeaders.value = []
}

const removeFile = () => {
  selectedFile.value = null
  previewData.value = []
  previewHeaders.value = []
  message.value = ''
  showConfirm.value = false
  if (fileInput.value) {
    fileInput.value.value = ''
  }
}

const formatFileSize = (bytes) => {
  if (bytes === 0) return '0 Bytes'
  const k = 1024
  const sizes = ['Bytes', 'KB', 'MB', 'GB']
  const i = Math.floor(Math.log(bytes) / Math.log(k))
  return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i]
}

const showConfirmDialog = () => {
  showConfirm.value = true
}

const cancelUpload = () => {
  showConfirm.value = false
}

const confirmUpload = async () => {
  if (!selectedFile.value) return

  uploading.value = true
  message.value = ''

  const formData = new FormData()
  formData.append('file', selectedFile.value)

  try {
    await api.post('/api/ctq/upload', formData, {
      headers: {
        'Content-Type': 'multipart/form-data'
      }
    })

    showConfirm.value = false
    message.value = 'File uploaded successfully!'
    messageType.value = 'success'

    setTimeout(() => {
      router.push('/dashboard')
    }, 1500)
  } catch (err) {
    showConfirm.value = false
    message.value = err.response?.data?.message || 'Failed to upload file. Please try again.'
    messageType.value = 'error'
  } finally {
    uploading.value = false
  }
}
</script>
