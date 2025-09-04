export interface User {
  userId: string;
  email: string;
  name: string;
  createdAt: string;
}

export interface UserProfile extends User {
  favoriteGenres?: string[];
  totalReviews?: number;
  averageRating?: number;
  favoriteBooks?: string[];
}

export interface UserStats {
  totalReviews: number;
  averageRating: number;
  favoriteGenres: string[];
  booksRead: number;
  reviewsThisMonth: number;
  joinedDate?: string; // Optional, can fallback to User.createdAt
}

export interface UpdateProfileRequest {
  name: string;
  email: string;
}