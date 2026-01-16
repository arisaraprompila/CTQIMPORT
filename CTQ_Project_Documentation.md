# CTQ Portal - Project Documentation

## Project Overview
CTQ Risk Import Portal - ระบบนำเข้าข้อมูล CTQ Risk Assessment สำหรับ THONGTHAI TEXTILE CO., LTD

## Technology Stack

### Frontend
- **Framework**: Vue 3 (Composition API)
- **Build Tool**: Vite 5.4
- **Router**: Vue Router 4
- **State Management**: Pinia
- **HTTP Client**: Axios
- **Styling**: Tailwind CSS

### Backend
- **Framework**: .NET Core 8.0 Web API
- **Database**: SQL Server (TTT_DB)
- **Authentication**: JWT Bearer Token + AD Authentication
- **ORM**: Entity Framework Core

---

## Project Structure

```
CTQImport/
├── ctq-frontend/               # Vue 3 Frontend
│   ├── src/
│   │   ├── components/         # Reusable components
│   │   │   ├── Layout.vue      # Main layout wrapper
│   │   │   └── Sidebar.vue     # Navigation sidebar
│   │   ├── views/              # Page components
│   │   │   ├── Login.vue       # Login page
│   │   │   ├── Dashboard.vue   # Risk dashboard
│   │   │   ├── ImportData.vue  # File upload/import
│   │   │   └── UploadHistory.vue # Upload history
│   │   ├── services/
│   │   │   └── api.js          # Axios instance with interceptors
│   │   ├── router/
│   │   │   └── index.js        # Vue Router configuration
│   │   └── main.js             # App entry point
│   ├── .env.development        # Dev environment variables
│   ├── .env.production         # Production environment variables
│   ├── vite.config.js          # Vite configuration
│   └── dist/                   # Production build output
│
├── ctq-backend/                # .NET Core Backend
│   ├── Controllers/
│   │   ├── AuthController.cs   # Authentication endpoints
│   │   └── CtqController.cs    # CTQ data endpoints
│   ├── Services/
│   │   ├── AuthService.cs      # JWT token service
│   │   ├── AdAuthService.cs    # AD authentication
│   │   ├── CtqService.cs       # CTQ business logic
│   │   └── FileService.cs      # Excel file processing
│   ├── Data/
│   │   └── CtqDbContext.cs     # EF Core DbContext
│   ├── Models/
│   │   └── CtqRisk.cs          # CTQ data model
│   ├── Program.cs              # App configuration
│   ├── appsettings.json        # Configuration
│   └── publish/                # Production build output
│       └── web.config          # IIS configuration
```

---

## Configuration Files

### Frontend: vite.config.js
```javascript
import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

export default defineConfig({
  plugins: [vue()],
  base: '/CtqUI/',              // Production base path
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: 'http://localhost:5000',
        changeOrigin: true
      }
    }
  }
})
```

### Frontend: .env.production
```
VITE_API_URL=https://uat.thongthaigroup.local/CtqAPI
```

### Frontend: .env.development
```
VITE_API_URL=http://localhost:5000
```

### Frontend: src/services/api.js
```javascript
import axios from 'axios'

const api = axios.create({
  baseURL: import.meta.env.VITE_API_URL,
  timeout: 30000
})

// Request interceptor - add token to headers
api.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('token')
    if (token) {
      config.headers.Authorization = `Bearer ${token}`
    }
    return config
  },
  (error) => {
    return Promise.reject(error)
  }
)

// Response interceptor - handle 401 errors
api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('token')
      localStorage.removeItem('user')
      window.location.href = '/login'
    }
    return Promise.reject(error)
  }
)

export default api
```

### Frontend: src/router/index.js
```javascript
import { createRouter, createWebHistory } from 'vue-router'

const routes = [
  { path: '/', redirect: '/login' },
  { path: '/login', name: 'Login', component: () => import('../views/Login.vue') },
  { path: '/dashboard', name: 'Dashboard', component: () => import('../views/Dashboard.vue'), meta: { requiresAuth: true } },
  { path: '/import', name: 'Import', component: () => import('../views/ImportData.vue'), meta: { requiresAuth: true } },
  { path: '/history', name: 'History', component: () => import('../views/UploadHistory.vue'), meta: { requiresAuth: true } }
]

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes
})

// Navigation guard
router.beforeEach((to, from, next) => {
  const isAuthenticated = localStorage.getItem('token')
  if (to.meta.requiresAuth && !isAuthenticated) {
    next('/login')
  } else {
    next()
  }
})

export default router
```

### Backend: appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=10.9.8.47;Database=TTT_DB;User Id=sa;Password=***;TrustServerCertificate=True;Encrypt=False;"
  },
  "JwtSettings": {
    "SecretKey": "YourSuperSecretKeyForJwtToken12345678901234567890",
    "Issuer": "CtqApi",
    "Audience": "CtqPortal",
    "ExpirationMinutes": 60
  },
  "AdSettings": {
    "ApiUrl": "http://label.thongthaigroup.local:2002"
  }
}
```

### Backend: Program.cs (CORS Configuration)
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowVueFrontend", policy =>
    {
        policy.WithOrigins(
                "http://localhost:5173",
                "http://localhost:3000",
                "https://uat.thongthaigroup.local",
                "http://uat.thongthaigroup.local"
              )
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});
```

### Backend: web.config (IIS)
```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <location path="." inheritInChildApplications="false">
    <system.webServer>
      <handlers>
        <add name="aspNetCore" path="*" verb="*" modules="AspNetCoreModuleV2" resourceType="Unspecified" />
      </handlers>
      <aspNetCore processPath="dotnet" arguments=".\CtqApi.dll" stdoutLogEnabled="true" stdoutLogFile=".\logs\stdout" hostingModel="inprocess">
        <environmentVariables>
          <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
        </environmentVariables>
      </aspNetCore>
    </system.webServer>
  </location>
</configuration>
```

---

## API Endpoints

### Authentication
| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | `/api/auth/login` | Login with AD credentials |

### CTQ Data
| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/ctq/risks` | Get all CTQ risk data |
| GET | `/api/ctq/summary` | Get risk summary (counts) |
| POST | `/api/ctq/preview` | Preview Excel file data |
| POST | `/api/ctq/upload` | Upload and save Excel data |
| GET | `/api/ctq/upload-history` | Get upload history |
| GET | `/api/ctq/download/{id}` | Download uploaded file |
| DELETE | `/api/ctq/upload-history/{id}` | Delete upload history |

---

## Excel Column Mapping

FileService.cs maps these Excel column names:

| Database Field | Accepted Excel Column Names |
|---------------|----------------------------|
| WorkingNo | Working#, WORKING_NO, WORKING NO, WORKING# |
| CtqStatus | STATUS, CTQ_STATUS |
| ScprFlag | SCPR (Y/N), SCPR_FLAG, SCPR |
| CtqRiskLevel | CTQ RISK LEVEL, CTQ_RISK_LEVEL, RISK_LEVEL |
| ArticleNo | ARTICLE#, ARTICLE_NO, ARTICLE |
| ModelNameShort | MODEL NAME SHORT, MODEL_NAME_SHORT |
| Season | SEASON |
| DevFactoryName | DEV FACTORY NAME, DEV_FACTORY_NAME |
| RetailIntroDate | RETAIL INTRO DATE, RETAIL_INTRO_DATE |

---

## Build Commands

### Frontend
```bash
# Development
cd ctq-frontend
npm install
npm run dev

# Production Build
npm run build
# Output: ctq-frontend/dist/
```

### Backend
```bash
# Development
cd ctq-backend
dotnet run

# Production Build
dotnet publish -c Release -o ./publish
# Output: ctq-backend/publish/
```

---

## Deployment

### IIS Server URLs
- **Frontend**: `https://uat.thongthaigroup.local/CtqUI/`
- **Backend API**: `https://uat.thongthaigroup.local/CtqAPI/`

### IIS Setup Requirements
1. Install .NET 8.0 Hosting Bundle
2. Create Application Pool with "No Managed Code"
3. Create IIS Application (not Virtual Directory)
4. Copy `publish/` folder contents to IIS path
5. Create `logs` folder for stdout logging
6. Ensure web.config has correct settings

### Deploy Frontend
1. Run `npm run build` in ctq-frontend
2. Copy contents of `dist/` folder to IIS `/CtqUI/` path

### Deploy Backend
1. Run `dotnet publish -c Release -o ./publish`
2. Copy contents of `publish/` folder to IIS `/CtqAPI/` path
3. Update web.config if needed (stdoutLogEnabled, etc.)
4. Restart IIS Application Pool

---

## Features

### Login Page
- AD Authentication via external API
- JWT token stored in localStorage
- Auto-redirect to dashboard after login

### Dashboard
- Summary cards: Total, High Risk, Medium Risk, Low Risk
- Data table with filters
- Export to CSV
- Import Data button

### Import Data
- Drag & drop file upload
- Support: .xlsx, .xls, .csv
- Preview all rows before saving
- Confirmation dialog before upload

### Upload History
- View all uploaded files
- Download original files
- Delete upload history

### Sidebar
- Navigation: Risk Dashboard, Upload History
- Logout button with confirmation
- User info display

---

## Database

### Table: FL_CTQ_Import
Existing table in TTT_DB database.

---

## Troubleshooting

### 404 Not Found on IIS
- Ensure IIS Application (not Virtual Directory) is created
- Check Application Pool is set to "No Managed Code"
- Verify .NET 8.0 Hosting Bundle is installed

### 405 Method Not Allowed
- This means API is working, but wrong HTTP method used
- Login endpoint requires POST, not GET

### Blank Page on Frontend
- Check `base` in vite.config.js matches IIS path
- Check `createWebHistory(import.meta.env.BASE_URL)` in router
- Verify assets path in browser DevTools

### CORS Errors
- Add production domain to CORS policy in Program.cs
- Rebuild and redeploy backend

---

## Last Updated
January 15, 2026
