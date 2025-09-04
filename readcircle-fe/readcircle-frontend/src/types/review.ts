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