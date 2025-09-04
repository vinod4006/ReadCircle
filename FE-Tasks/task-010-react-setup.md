# Task 010: Frontend React Application Setup

## Objective
Set up React 18 application with TypeScript, create project structure, configure routing, state management, and API integration layer.

## Prerequisites
- Backend API completed and running
- Node.js 18+ installed
- npm or yarn package manager

## Tasks

### 10.1 Create React Application with TypeScript

```bash
# Create React app with TypeScript template
npx create-react-app readcircle-frontend --template typescript

# Navigate to project directory
cd readcircle-frontend

# Install additional dependencies
npm install @tanstack/react-query @tanstack/react-query-devtools
npm install zustand
npm install react-router-dom
npm install axios
npm install tailwindcss @tailwindcss/forms @tailwindcss/typography
npm install lucide-react
npm install react-hot-toast
npm install @hookform/resolvers yup react-hook-form
npm install clsx tailwind-merge

# Install development dependencies
npm install -D @types/node
npm install -D tailwindcss postcss autoprefixer
npm install -D @tailwindcss/forms @tailwindcss/typography

# Initialize Tailwind CSS
npx tailwindcss init -p
```

### 10.2 Configure Tailwind CSS

#### tailwind.config.js
```javascript
/** @type {import('tailwindcss').Config} */
module.exports = {
  content: [
    "./src/**/*.{js,jsx,ts,tsx}",
  ],
  theme: {
    extend: {
      colors: {
        primary: {
          50: '#eff6ff',
          100: '#dbeafe',
          200: '#bfdbfe',
          300: '#93c5fd',
          400: '#60a5fa',
          500: '#3b82f6',
          600: '#2563eb',
          700: '#1d4ed8',
          800: '#1e40af',
          900: '#1e3a8a',
        },
      },
      fontFamily: {
        sans: ['Inter', 'system-ui', 'sans-serif'],
        serif: ['Merriweather', 'serif'],
      },
    },
  },
  plugins: [
    require('@tailwindcss/forms'),
    require('@tailwindcss/typography'),
  ],
}
```

#### src/index.css
```css
@tailwind base;
@tailwind components;
@tailwind utilities;

@import url('https://fonts.googleapis.com/css2?family=Inter:wght@300;400;500;600;700&family=Merriweather:wght@300;400;700&display=swap');

@layer base {
  html {
    font-family: 'Inter', system-ui, sans-serif;
  }
  
  h1, h2, h3, h4, h5, h6 {
    font-family: 'Merriweather', serif;
  }
}

@layer components {
  .btn-primary {
    @apply bg-primary-600 hover:bg-primary-700 text-white font-medium py-2 px-4 rounded-lg transition-colors duration-200 disabled:opacity-50 disabled:cursor-not-allowed;
  }
  
  .btn-secondary {
    @apply bg-gray-200 hover:bg-gray-300 text-gray-900 font-medium py-2 px-4 rounded-lg transition-colors duration-200;
  }
  
  .btn-outline {
    @apply border border-primary-600 text-primary-600 hover:bg-primary-50 font-medium py-2 px-4 rounded-lg transition-colors duration-200;
  }
  
  .input-field {
    @apply block w-full rounded-lg border-gray-300 shadow-sm focus:border-primary-500 focus:ring-primary-500;
  }
  
  .card {
    @apply bg-white rounded-lg shadow-sm border border-gray-200 p-6;
  }
}
```

### 10.3 Create Project Structure

```
readcircle-frontend/
??? src/
?   ??? components/
?   ?   ??? common/
?   ?   ?   ??? Layout.tsx
?   ?   ?   ??? Header.tsx
?   ?   ?   ??? Footer.tsx
?   ?   ?   ??? Loading.tsx
?   ?   ?   ??? ErrorBoundary.tsx
?   ?   ?   ??? ProtectedRoute.tsx
?   ?   ??? auth/
?   ?   ?   ??? LoginForm.tsx
?   ?   ?   ??? RegisterForm.tsx
?   ?   ?   ??? AuthLayout.tsx
?   ?   ??? books/
?   ?   ?   ??? BookCard.tsx
?   ?   ?   ??? BookGrid.tsx
?   ?   ?   ??? BookSearch.tsx
?   ?   ?   ??? BookDetails.tsx
?   ?   ?   ??? BookFilters.tsx
?   ?   ??? reviews/
?   ?   ?   ??? ReviewCard.tsx
?   ?   ?   ??? ReviewForm.tsx
?   ?   ?   ??? ReviewList.tsx
?   ?   ?   ??? StarRating.tsx
?   ?   ??? recommendations/
?   ?   ?   ??? RecommendationCard.tsx
?   ?   ?   ??? RecommendationList.tsx
?   ?   ?   ??? RecommendationFilters.tsx
?   ?   ??? user/
?   ?       ??? ProfileForm.tsx
?   ?       ??? FavoritesList.tsx
?   ?       ??? UserStats.tsx
?   ?       ??? ReviewHistory.tsx
?   ??? pages/
?   ?   ??? HomePage.tsx
?   ?   ??? BooksPage.tsx
?   ?   ??? BookDetailsPage.tsx
?   ?   ??? RecommendationsPage.tsx
?   ?   ??? ProfilePage.tsx
?   ?   ??? LoginPage.tsx
?   ?   ??? RegisterPage.tsx
?   ?   ??? NotFoundPage.tsx
?   ??? hooks/
?   ?   ??? useAuth.ts
?   ?   ??? useBooks.ts
?   ?   ??? useReviews.ts
?   ?   ??? useRecommendations.ts
?   ?   ??? useUser.ts
?   ?   ??? useLocalStorage.ts
?   ??? services/
?   ?   ??? api.ts
?   ?   ??? auth.ts
?   ?   ??? books.ts
?   ?   ??? reviews.ts
?   ?   ??? recommendations.ts
?   ?   ??? user.ts
?   ??? store/
?   ?   ??? authStore.ts
?   ?   ??? uiStore.ts
?   ?   ??? index.ts
?   ??? types/
?   ?   ??? auth.ts
?   ?   ??? book.ts
?   ?   ??? review.ts
?   ?   ??? user.ts
?   ?   ??? recommendation.ts
?   ?   ??? api.ts
?   ??? utils/
?   ?   ??? cn.ts
?   ?   ??? formatters.ts
?   ?   ??? validators.ts
?   ?   ??? constants.ts
?   ??? App.tsx
?   ??? index.tsx
?   ??? ...
```

### 10.4 Create TypeScript Types

#### src/types/api.ts
```typescript
export interface ApiResponse<T> {
  success: boolean;
  data?: T;
  message: string;
  errors: string[];
  metadata?: Record<string, any>;
}

export interface PaginatedResponse<T> extends ApiResponse<T[]> {
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface ErrorResponse {
  success: false;
  message: string;
  errors: string[];
}
```

#### src/types/auth.ts
```typescript
export interface User {
  userId: string;
  email: string;
  name: string;
  createdAt: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
  name: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: User;
}

export interface RefreshTokenRequest {
  refreshToken: string;
}
```

#### src/types/book.ts
```typescript
export interface Book {
  bookId: string;
  title: string;
  author: string;
  description?: string;
  coverImageUrl?: string;
  genres: string[];
  publishedYear?: number;
  averageRating: number;
  totalReviews: number;
  createdAt: string;
}

export interface BookDetail extends Book {
  recentReviews: Review[];
  isUserFavorite: boolean;
  userReview?: Review;
}

export interface BookSearchRequest {
  page?: number;
  pageSize?: number;
  search?: string;
  genres?: string[];
  sortBy?: BookSortBy;
  sortDirection?: SortDirection;
  minRating?: number;
  minYear?: number;
  maxYear?: number;
}

export enum BookSortBy {
  Title = 'title',
  Author = 'author',
  Rating = 'rating',
  Year = 'year',
  ReviewCount = 'reviewCount',
  Relevance = 'relevance'
}

export enum SortDirection {
  Ascending = 'ascending',
  Descending = 'descending'
}
```

#### src/types/review.ts
```typescript
export interface Review {
  reviewId: string;
  bookId: string;
  userId: string;
  userName: string;
  text: string;
  rating: number;
  createdAt: string;
  updatedAt: string;
  bookTitle?: string;
  bookAuthor?: string;
  bookCoverImageUrl?: string;
}

export interface CreateReviewRequest {
  bookId: string;
  text: string;
  rating: number;
}

export interface UpdateReviewRequest {
  text: string;
  rating: number;
}
```

#### src/types/recommendation.ts
```typescript
export interface Recommendation extends Book {
  recommendationType: string;
  score: number;
  reason: string;
  generatedAt: string;
}

export interface RecommendationResponse {
  recommendations: Recommendation[];
  algorithm: string;
  generatedAt: string;
  metadata: Record<string, any>;
}

export interface RecommendationRequest {
  count?: number;
  excludeGenres?: string[];
  includeGenres?: string[];
  minRating?: number;
  excludeAlreadyRead?: boolean;
  excludeFavorites?: boolean;
  type?: RecommendationType;
}

export enum RecommendationType {
  TopRated = 'topRated',
  Collaborative = 'collaborative',
  ContentBased = 'contentBased',
  LLM = 'llm',
  Mixed = 'mixed'
}
```

### 10.5 Create API Service Layer

#### src/services/api.ts
```typescript
import axios, { AxiosError, AxiosResponse } from 'axios';
import { toast } from 'react-hot-toast';
import { authStore } from '../store/authStore';

const API_BASE_URL = process.env.REACT_APP_API_URL || 'http://localhost:5000/api/v1';

// Create axios instance
export const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Request interceptor to add auth token
api.interceptors.request.use(
  (config) => {
    const token = authStore.getState().accessToken;
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

// Response interceptor for token refresh
api.interceptors.response.use(
  (response: AxiosResponse) => response,
  async (error: AxiosError) => {
    const originalRequest = error.config as any;

    if (error.response?.status === 401 && !originalRequest._retry) {
      originalRequest._retry = true;

      try {
        const refreshToken = authStore.getState().refreshToken;
        if (refreshToken) {
          await authStore.getState().refreshToken();
          
          // Retry the original request with new token
          const newToken = authStore.getState().accessToken;
          if (newToken && originalRequest.headers) {
            originalRequest.headers.Authorization = `Bearer ${newToken}`;
          }
          
          return api(originalRequest);
        }
      } catch (refreshError) {
        // Refresh failed, logout user
        authStore.getState().logout();
        toast.error('Session expired. Please login again.');
        window.location.href = '/login';
      }
    }

    // Handle other errors
    if (error.response?.status >= 500) {
      toast.error('Server error. Please try again later.');
    }

    return Promise.reject(error);
  }
);

// Generic API error handler
export const handleApiError = (error: any): string => {
  if (error.response?.data?.message) {
    return error.response.data.message;
  }
  
  if (error.response?.data?.errors?.length > 0) {
    return error.response.data.errors[0];
  }
  
  if (error.message) {
    return error.message;
  }
  
  return 'An unexpected error occurred';
};

export default api;
```

#### src/services/auth.ts
```typescript
import { AuthResponse, LoginRequest, RegisterRequest, RefreshTokenRequest, User } from '../types/auth';
import { ApiResponse } from '../types/api';
import api from './api';

export const authService = {
  async login(credentials: LoginRequest): Promise<AuthResponse> {
    const response = await api.post<ApiResponse<AuthResponse>>('/auth/login', credentials);
    return response.data.data!;
  },

  async register(userData: RegisterRequest): Promise<AuthResponse> {
    const response = await api.post<ApiResponse<AuthResponse>>('/auth/register', userData);
    return response.data.data!;
  },

  async refreshToken(refreshTokenRequest: RefreshTokenRequest): Promise<AuthResponse> {
    const response = await api.post<ApiResponse<AuthResponse>>('/auth/refresh', refreshTokenRequest);
    return response.data.data!;
  },

  async logout(refreshToken: string): Promise<void> {
    await api.post('/auth/logout', { refreshToken });
  },

  async getCurrentUser(): Promise<User> {
    const response = await api.get<ApiResponse<User>>('/auth/me');
    return response.data.data!;
  },
};
```

#### src/services/books.ts
```typescript
import { Book, BookDetail, BookSearchRequest } from '../types/book';
import { ApiResponse, PaginatedResponse } from '../types/api';
import api from './api';

export const booksService = {
  async getBooks(searchRequest: BookSearchRequest): Promise<PaginatedResponse<Book>> {
    const params = new URLSearchParams();
    
    Object.entries(searchRequest).forEach(([key, value]) => {
      if (value !== undefined && value !== null) {
        if (Array.isArray(value)) {
          value.forEach(item => params.append(key, item.toString()));
        } else {
          params.append(key, value.toString());
        }
      }
    });

    const response = await api.get<PaginatedResponse<Book>>(`/books?${params.toString()}`);
    return response.data;
  },

  async getBookById(bookId: string): Promise<BookDetail> {
    const response = await api.get<ApiResponse<BookDetail>>(`/books/${bookId}`);
    return response.data.data!;
  },

  async getGenres(): Promise<string[]> {
    const response = await api.get<ApiResponse<string[]>>('/books/genres');
    return response.data.data!;
  },
};
```

### 10.6 Create Zustand Store for Authentication

#### src/store/authStore.ts
```typescript
import { create } from 'zustand';
import { persist } from 'zustand/middleware';
import { User, LoginRequest, RegisterRequest } from '../types/auth';
import { authService } from '../services/auth';
import { toast } from 'react-hot-toast';

interface AuthState {
  user: User | null;
  accessToken: string | null;
  refreshToken: string | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  
  // Actions
  login: (credentials: LoginRequest) => Promise<void>;
  register: (userData: RegisterRequest) => Promise<void>;
  logout: () => void;
  refreshToken: () => Promise<void>;
  clearError: () => void;
  checkAuth: () => Promise<void>;
}

export const authStore = create<AuthState>()(
  persist(
    (set, get) => ({
      user: null,
      accessToken: null,
      refreshToken: null,
      isAuthenticated: false,
      isLoading: false,

      login: async (credentials: LoginRequest) => {
        try {
          set({ isLoading: true });
          
          const authResponse = await authService.login(credentials);
          
          set({
            user: authResponse.user,
            accessToken: authResponse.accessToken,
            refreshToken: authResponse.refreshToken,
            isAuthenticated: true,
            isLoading: false,
          });
          
          toast.success('Login successful!');
        } catch (error: any) {
          set({ isLoading: false });
          const errorMessage = error.response?.data?.message || 'Login failed';
          toast.error(errorMessage);
          throw error;
        }
      },

      register: async (userData: RegisterRequest) => {
        try {
          set({ isLoading: true });
          
          const authResponse = await authService.register(userData);
          
          set({
            user: authResponse.user,
            accessToken: authResponse.accessToken,
            refreshToken: authResponse.refreshToken,
            isAuthenticated: true,
            isLoading: false,
          });
          
          toast.success('Registration successful!');
        } catch (error: any) {
          set({ isLoading: false });
          const errorMessage = error.response?.data?.message || 'Registration failed';
          toast.error(errorMessage);
          throw error;
        }
      },

      logout: () => {
        const currentRefreshToken = get().refreshToken;
        
        // Clear state first
        set({
          user: null,
          accessToken: null,
          refreshToken: null,
          isAuthenticated: false,
          isLoading: false,
        });
        
        // Call logout API in background (don't wait for it)
        if (currentRefreshToken) {
          authService.logout(currentRefreshToken).catch(() => {
            // Ignore errors during logout
          });
        }
        
        toast.success('Logged out successfully');
      },

      refreshToken: async () => {
        try {
          const currentRefreshToken = get().refreshToken;
          if (!currentRefreshToken) {
            throw new Error('No refresh token available');
          }

          const authResponse = await authService.refreshToken({ 
            refreshToken: currentRefreshToken 
          });
          
          set({
            user: authResponse.user,
            accessToken: authResponse.accessToken,
            refreshToken: authResponse.refreshToken,
            isAuthenticated: true,
          });
        } catch (error) {
          // Refresh failed, logout user
          get().logout();
          throw error;
        }
      },

      clearError: () => {
        // For future error state management
      },

      checkAuth: async () => {
        try {
          const accessToken = get().accessToken;
          if (!accessToken) {
            return;
          }

          set({ isLoading: true });
          const user = await authService.getCurrentUser();
          
          set({
            user,
            isAuthenticated: true,
            isLoading: false,
          });
        } catch (error) {
          // Token might be expired, try refresh
          try {
            await get().refreshToken();
          } catch (refreshError) {
            get().logout();
          }
          set({ isLoading: false });
        }
      },
    }),
    {
      name: 'auth-storage',
      partialize: (state) => ({
        user: state.user,
        accessToken: state.accessToken,
        refreshToken: state.refreshToken,
        isAuthenticated: state.isAuthenticated,
      }),
    }
  )
);
```

### 10.7 Create UI Store for Global UI State

#### src/store/uiStore.ts
```typescript
import { create } from 'zustand';

interface UIState {
  sidebarOpen: boolean;
  searchQuery: string;
  selectedGenres: string[];
  isLoading: boolean;
  
  // Actions
  setSidebarOpen: (open: boolean) => void;
  setSearchQuery: (query: string) => void;
  setSelectedGenres: (genres: string[]) => void;
  setLoading: (loading: boolean) => void;
  clearFilters: () => void;
}

export const uiStore = create<UIState>((set) => ({
  sidebarOpen: false,
  searchQuery: '',
  selectedGenres: [],
  isLoading: false,

  setSidebarOpen: (open) => set({ sidebarOpen: open }),
  setSearchQuery: (query) => set({ searchQuery: query }),
  setSelectedGenres: (genres) => set({ selectedGenres: genres }),
  setLoading: (loading) => set({ isLoading: loading }),
  clearFilters: () => set({ searchQuery: '', selectedGenres: [] }),
}));
```

### 10.8 Create Utility Functions

#### src/utils/cn.ts
```typescript
import { clsx, type ClassValue } from 'clsx';
import { twMerge } from 'tailwind-merge';

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}
```

#### src/utils/formatters.ts
```typescript
export const formatDate = (dateString: string): string => {
  const date = new Date(dateString);
  return new Intl.DateTimeFormat('en-US', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
  }).format(date);
};

export const formatDateTime = (dateString: string): string => {
  const date = new Date(dateString);
  return new Intl.DateTimeFormat('en-US', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  }).format(date);
};

export const formatRating = (rating: number): string => {
  return rating.toFixed(1);
};

export const truncateText = (text: string, maxLength: number): string => {
  if (text.length <= maxLength) return text;
  return text.slice(0, maxLength) + '...';
};

export const formatGenres = (genres: string[]): string => {
  if (genres.length === 0) return '';
  if (genres.length === 1) return genres[0];
  if (genres.length === 2) return genres.join(' & ');
  return `${genres.slice(0, 2).join(', ')} & ${genres.length - 2} more`;
};
```

### 10.9 Create Constants

#### src/utils/constants.ts
```typescript
export const API_ENDPOINTS = {
  AUTH: {
    LOGIN: '/auth/login',
    REGISTER: '/auth/register',
    REFRESH: '/auth/refresh',
    LOGOUT: '/auth/logout',
    ME: '/auth/me',
  },
  BOOKS: {
    LIST: '/books',
    DETAIL: (id: string) => `/books/${id}`,
    GENRES: '/books/genres',
    REVIEWS: (id: string) => `/books/${id}/reviews`,
  },
  REVIEWS: {
    LIST: '/reviews',
    DETAIL: (id: string) => `/reviews/${id}`,
    CREATE: '/reviews',
    UPDATE: (id: string) => `/reviews/${id}`,
    DELETE: (id: string) => `/reviews/${id}`,
    MY_REVIEWS: '/reviews/my-reviews',
    MY_REVIEW_FOR_BOOK: (bookId: string) => `/reviews/book/${bookId}/my-review`,
  },
  USERS: {
    PROFILE: '/users/profile',
    FAVORITES: '/users/favorites',
    ADD_FAVORITE: (bookId: string) => `/users/favorites/${bookId}`,
    REMOVE_FAVORITE: (bookId: string) => `/users/favorites/${bookId}`,
    STATS: '/users/stats',
  },
  RECOMMENDATIONS: {
    LIST: '/recommendations',
    TOP_RATED: '/recommendations/top-rated',
    COLLABORATIVE: '/recommendations/collaborative',
    CONTENT_BASED: '/recommendations/content-based',
    LLM: '/recommendations/llm',
    GENERATE: '/recommendations/generate',
  },
} as const;

export const ROUTES = {
  HOME: '/',
  BOOKS: '/books',
  BOOK_DETAIL: (id: string) => `/books/${id}`,
  RECOMMENDATIONS: '/recommendations',
  PROFILE: '/profile',
  LOGIN: '/login',
  REGISTER: '/register',
  NOT_FOUND: '/404',
} as const;

export const PAGINATION = {
  DEFAULT_PAGE_SIZE: 20,
  MAX_PAGE_SIZE: 50,
} as const;

export const RATINGS = {
  MIN: 1,
  MAX: 5,
  STARS: [1, 2, 3, 4, 5] as const,
} as const;

export const STORAGE_KEYS = {
  AUTH_TOKEN: 'auth-token',
  REFRESH_TOKEN: 'refresh-token',
  USER_PREFERENCES: 'user-preferences',
} as const;
```

### 10.10 Create React Query Setup

#### src/App.tsx
```typescript
import React, { useEffect } from 'react';
import { BrowserRouter as Router, Routes, Route } from 'react-router-dom';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { ReactQueryDevtools } from '@tanstack/react-query-devtools';
import { Toaster } from 'react-hot-toast';

import { authStore } from './store/authStore';
import { Layout } from './components/common/Layout';
import { ProtectedRoute } from './components/common/ProtectedRoute';
import { ErrorBoundary } from './components/common/ErrorBoundary';

// Pages
import HomePage from './pages/HomePage';
import BooksPage from './pages/BooksPage';
import BookDetailsPage from './pages/BookDetailsPage';
import RecommendationsPage from './pages/RecommendationsPage';
import ProfilePage from './pages/ProfilePage';
import LoginPage from './pages/LoginPage';
import RegisterPage from './pages/RegisterPage';
import NotFoundPage from './pages/NotFoundPage';

// Create React Query client
const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 1,
      refetchOnWindowFocus: false,
      staleTime: 5 * 60 * 1000, // 5 minutes
    },
    mutations: {
      retry: 1,
    },
  },
});

function App() {
  useEffect(() => {
    // Check authentication status on app startup
    authStore.getState().checkAuth();
  }, []);

  return (
    <ErrorBoundary>
      <QueryClientProvider client={queryClient}>
        <Router>
          <div className="min-h-screen bg-gray-50">
            <Routes>
              {/* Public routes */}
              <Route path="/login" element={<LoginPage />} />
              <Route path="/register" element={<RegisterPage />} />
              
              {/* Routes with layout */}
              <Route path="/" element={<Layout />}>
                <Route index element={<HomePage />} />
                <Route path="books" element={<BooksPage />} />
                <Route path="books/:id" element={<BookDetailsPage />} />
                
                {/* Protected routes */}
                <Route path="recommendations" element={
                  <ProtectedRoute>
                    <RecommendationsPage />
                  </ProtectedRoute>
                } />
                <Route path="profile" element={
                  <ProtectedRoute>
                    <ProfilePage />
                  </ProtectedRoute>
                } />
              </Route>
              
              {/* 404 */}
              <Route path="*" element={<NotFoundPage />} />
            </Routes>
            
            {/* Global toast notifications */}
            <Toaster
              position="top-right"
              toastOptions={{
                duration: 4000,
                style: {
                  background: '#363636',
                  color: '#fff',
                },
                success: {
                  duration: 3000,
                  iconTheme: {
                    primary: '#4ade80',
                    secondary: '#fff',
                  },
                },
                error: {
                  duration: 5000,
                  iconTheme: {
                    primary: '#ef4444',
                    secondary: '#fff',
                  },
                },
              }}
            />
          </div>
        </Router>
        
        {/* React Query DevTools */}
        <ReactQueryDevtools initialIsOpen={false} />
      </QueryClientProvider>
    </ErrorBoundary>
  );
}

export default App;
```

## Acceptance Criteria
- [ ] React 18 application created with TypeScript
- [ ] Tailwind CSS configured and styled
- [ ] Project structure organized with proper separation of concerns
- [ ] TypeScript types defined for all API responses
- [ ] API service layer with axios and interceptors
- [ ] Zustand stores for authentication and UI state
- [ ] React Query configured for server state management
- [ ] Routing setup with protected routes
- [ ] Error handling and toast notifications
- [ ] Development tools (React Query DevTools) configured
- [ ] Build system working without errors

## Next Task
Task 011: Authentication Components Implementation

## Estimated Time
4-5 hours