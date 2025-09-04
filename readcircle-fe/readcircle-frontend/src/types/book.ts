import { Review } from './review';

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