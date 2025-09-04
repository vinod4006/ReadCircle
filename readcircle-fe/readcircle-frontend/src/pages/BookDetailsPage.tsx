import React, { useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { ArrowLeft, Star, Users } from 'lucide-react';

import { useBook } from '../hooks/useBooks';
import { useBookReviews, useMyReviewForBook, useCreateReview, useUpdateReview, useDeleteReview } from '../hooks/useReviews';
import { useToggleFavorite } from '../hooks/useUser';
import { BookDetails } from '../components/books/BookDetails';
import { ReviewList } from '../components/reviews/ReviewList';
import { ReviewForm } from '../components/reviews/ReviewForm';
import { Loading, LoadingPage } from '../components/common/Loading';
import { authStore } from '../store/authStore';
import { Review } from '../types/review';

const BookDetailsPage: React.FC = () => {
  const { id: bookId } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { isAuthenticated } = authStore();
  
  const [showReviewForm, setShowReviewForm] = useState(false);
  const [editingReview, setEditingReview] = useState<Review | null>(null);
  const [reviewsPage, setReviewsPage] = useState(1);

  // Queries
  const { data: book, isLoading: bookLoading, error: bookError } = useBook(bookId!);
  const { data: reviewsData, isLoading: reviewsLoading } = useBookReviews(bookId!, reviewsPage);
  const { data: myReview } = useMyReviewForBook(bookId!);

  // Mutations
  const createReviewMutation = useCreateReview();
  const updateReviewMutation = useUpdateReview();
  const deleteReviewMutation = useDeleteReview();
  const toggleFavoriteMutation = useToggleFavorite();

  const handleWriteReview = () => {
    if (!isAuthenticated) {
      navigate('/login', { state: { from: { pathname: `/books/${bookId}` } } });
      return;
    }
    setEditingReview(null);
    setShowReviewForm(true);
  };

  const handleEditReview = (review: Review) => {
    setEditingReview(review);
    setShowReviewForm(true);
  };

  const handleCloseReviewForm = () => {
    setShowReviewForm(false);
    setEditingReview(null);
  };

  const handleSubmitReview = async (data: any) => {
    try {
      if (editingReview) {
        await updateReviewMutation.mutateAsync({
          reviewId: editingReview.reviewId,
          data,
        });
      } else {
        await createReviewMutation.mutateAsync(data);
      }
      handleCloseReviewForm();
    } catch (error) {
      // Error is handled by the mutation
    }
  };

  const handleDeleteReview = async (reviewId: string) => {
    try {
      await deleteReviewMutation.mutateAsync(reviewId);
    } catch (error) {
      // Error is handled by the mutation
    }
  };

  const handleLoadMoreReviews = () => {
    setReviewsPage(prev => prev + 1);
  };

  const handleFavoriteToggle = () => {
    if (!isAuthenticated) {
      navigate('/login', { state: { from: { pathname: `/books/${bookId}` } } });
      return;
    }
    
    if (book) {
      toggleFavoriteMutation.mutate({
        bookId: book.bookId,
        isFavorite: book.isUserFavorite || false,
      });
    }
  };

  if (bookLoading) {
    return <LoadingPage />;
  }

  if (bookError || !book) {
    return (
      <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
        <div className="text-center">
          <h1 className="text-2xl font-bold text-gray-900 mb-4">Book Not Found</h1>
          <p className="text-gray-600 mb-6">
            The book you're looking for doesn't exist or has been removed.
          </p>
          <button
            onClick={() => navigate('/books')}
            className="inline-flex items-center px-4 py-2 border border-transparent text-base font-medium rounded-md shadow-sm text-white bg-primary-600 hover:bg-primary-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500"
          >
            Browse Books
          </button>
        </div>
      </div>
    );
  }

  const allReviews = reviewsData?.data || [];
  const hasMoreReviews = reviewsData?.hasNextPage || false;

  return (
    <div className="max-w-6xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      {/* Back Button */}
      <button
        onClick={() => navigate(-1)}
        className="flex items-center text-gray-600 hover:text-gray-900 mb-6"
      >
        <ArrowLeft className="h-4 w-4 mr-2" />
        Back
      </button>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-8">
        {/* Main Content */}
        <div className="lg:col-span-2 space-y-8">
          {/* Book Details */}
          <BookDetails
            book={book}
            isFavorite={book.isUserFavorite}
            onFavoriteToggle={handleFavoriteToggle}
            onWriteReview={handleWriteReview}
            isToggling={toggleFavoriteMutation.isPending}
          />

          {/* Reviews Section */}
          <div>
            <ReviewList
              reviews={allReviews}
              totalCount={reviewsData?.totalCount}
              isLoading={reviewsLoading && reviewsPage === 1}
              isLoadingMore={reviewsLoading && reviewsPage > 1}
              hasMore={hasMoreReviews}
              onLoadMore={handleLoadMoreReviews}
              onEdit={handleEditReview}
              onDelete={handleDeleteReview}
            />
          </div>
        </div>

        {/* Sidebar */}
        <div className="space-y-6">
          {/* Quick Stats */}
          <div className="bg-white rounded-lg border border-gray-200 p-6">
            <h3 className="text-lg font-semibold text-gray-900 mb-4">Book Stats</h3>
            
            <div className="space-y-4">
              <div className="flex items-center justify-between">
                <div className="flex items-center">
                  <Star className="h-4 w-4 text-yellow-400 mr-2" />
                  <span className="text-sm text-gray-600">Average Rating</span>
                </div>
                <span className="font-semibold">
                  {book.averageRating > 0 ? book.averageRating.toFixed(1) : 'No ratings'}
                </span>
              </div>
              
              <div className="flex items-center justify-between">
                <div className="flex items-center">
                  <Users className="h-4 w-4 text-gray-400 mr-2" />
                  <span className="text-sm text-gray-600">Total Reviews</span>
                </div>
                <span className="font-semibold">{book.totalReviews}</span>
              </div>
            </div>

            {/* Write Review Button for Sidebar */}
            {isAuthenticated && !myReview && (
              <button
                onClick={handleWriteReview}
                className="w-full mt-4 inline-flex items-center justify-center px-4 py-2 border border-transparent text-base font-medium rounded-md shadow-sm text-white bg-primary-600 hover:bg-primary-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500"
              >
                Write a Review
              </button>
            )}

            {/* User's Review Status */}
            {myReview && (
              <div className="mt-4 p-3 bg-blue-50 border border-blue-200 rounded-lg">
                <p className="text-sm text-blue-800 font-medium">
                  You've reviewed this book
                </p>
                <p className="text-sm text-blue-600 mt-1">
                  Your rating: {myReview.rating}/5 stars
                </p>
                <button
                  onClick={() => handleEditReview(myReview)}
                  className="text-sm text-blue-600 hover:text-blue-700 font-medium mt-2"
                >
                  Edit your review
                </button>
              </div>
            )}
          </div>

          {/* Related Books/Recommendations - Placeholder */}
          <div className="bg-white rounded-lg border border-gray-200 p-6">
            <h3 className="text-lg font-semibold text-gray-900 mb-4">
              More by {book.author}
            </h3>
            <p className="text-sm text-gray-600">
              Discover more books by this author and similar titles.
            </p>
            <button className="w-full mt-3 inline-flex items-center justify-center px-4 py-2 border border-gray-300 rounded-md shadow-sm text-sm font-medium text-gray-700 bg-white hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500">
              View Recommendations
            </button>
          </div>
        </div>
      </div>

      {/* Review Form Modal */}
      <ReviewForm
        bookId={bookId!}
        bookTitle={book.title}
        existingReview={editingReview || undefined}
        isOpen={showReviewForm}
        onClose={handleCloseReviewForm}
        onSubmit={handleSubmitReview}
        isSubmitting={createReviewMutation.isPending || updateReviewMutation.isPending}
      />
    </div>
  );
};

export default BookDetailsPage;