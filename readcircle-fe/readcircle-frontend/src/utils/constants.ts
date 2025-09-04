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