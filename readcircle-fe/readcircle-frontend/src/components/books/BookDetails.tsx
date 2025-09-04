import React, { useState } from 'react';
import { Heart, Share2, Calendar, Users, Star, MessageCircle } from 'lucide-react';
import { BookDetail } from '../../types/book';
import { StarRating } from '../reviews/StarRating';
import { formatDate, formatGenres } from '../../utils/formatters';
import { cn } from '../../utils/cn';
import { toast } from 'react-hot-toast';

interface BookDetailsProps {
  book: BookDetail;
  isFavorite?: boolean;
  onFavoriteToggle?: () => void;
  onWriteReview?: () => void;
  isToggling?: boolean;
  className?: string;
}

export const BookDetails: React.FC<BookDetailsProps> = ({
  book,
  isFavorite = false,
  onFavoriteToggle,
  onWriteReview,
  isToggling = false,
  className,
}) => {
  const [isDescriptionExpanded, setIsDescriptionExpanded] = useState(false);

  const handleShare = async () => {
    if (navigator.share) {
      try {
        await navigator.share({
          title: book.title,
          text: `Check out "${book.title}" by ${book.author}`,
          url: window.location.href,
        });
      } catch (error) {
        // Fallback to clipboard
        copyToClipboard();
      }
    } else {
      copyToClipboard();
    }
  };

  const copyToClipboard = () => {
    navigator.clipboard.writeText(window.location.href);
    toast.success('Link copied to clipboard!');
  };

  const shouldTruncateDescription = book.description && book.description.length > 500;
  const displayDescription = shouldTruncateDescription && !isDescriptionExpanded
    ? book.description!.slice(0, 500) + '...'
    : book.description;

  return (
    <div className={cn('bg-white rounded-lg shadow-sm border border-gray-200', className)}>
      <div className="md:flex">
        {/* Book Cover */}
        <div className="md:w-80 md:flex-shrink-0">
          <div className="aspect-[3/4] bg-gray-100 overflow-hidden md:rounded-l-lg">
            {book.coverImageUrl ? (
              <img
                src={book.coverImageUrl}
                alt={`Cover of ${book.title}`}
                className="w-full h-full object-cover"
              />
            ) : (
              <div className="w-full h-full flex items-center justify-center bg-gradient-to-br from-primary-100 to-primary-200">
                <div className="text-center p-6">
                  <div className="text-primary-600 text-sm font-medium mb-2">
                    {formatGenres(book.genres.slice(0, 2))}
                  </div>
                  <div className="text-primary-800 text-lg font-bold leading-tight">
                    {book.title}
                  </div>
                </div>
              </div>
            )}
          </div>
        </div>

        {/* Book Information */}
        <div className="flex-1 p-6">
          {/* Header */}
          <div className="flex justify-between items-start mb-4">
            <div className="flex-1">
              <h1 className="text-2xl font-bold text-gray-900 mb-2">
                {book.title}
              </h1>
              <p className="text-lg text-gray-600 mb-3">
                by {book.author}
              </p>
            </div>

            {/* Action Buttons */}
            <div className="flex space-x-2 ml-4">
              <button
                onClick={onFavoriteToggle}
                disabled={isToggling}
                className={cn(
                  'p-2 rounded-full transition-colors disabled:opacity-50',
                  isFavorite
                    ? 'bg-red-100 text-red-600 hover:bg-red-200'
                    : 'bg-gray-100 text-gray-400 hover:text-red-500 hover:bg-red-50'
                )}
                title={isFavorite ? 'Remove from favorites' : 'Add to favorites'}
              >
                <Heart className={cn('h-5 w-5', isFavorite && 'fill-current')} />
              </button>
              
              <button
                onClick={handleShare}
                className="p-2 rounded-full bg-gray-100 text-gray-400 hover:text-gray-600 hover:bg-gray-200 transition-colors"
                title="Share this book"
              >
                <Share2 className="h-5 w-5" />
              </button>
            </div>
          </div>

          {/* Rating and Stats */}
          <div className="flex items-center space-x-6 mb-6">
            {book.averageRating > 0 ? (
              <div className="flex items-center space-x-2">
                <StarRating rating={book.averageRating} size="lg" />
                <span className="text-lg font-semibold text-gray-900">
                  {book.averageRating.toFixed(1)}
                </span>
              </div>
            ) : (
              <div className="flex items-center text-gray-500">
                <Star className="h-5 w-5 mr-1" />
                <span>No ratings yet</span>
              </div>
            )}

            <div className="flex items-center text-gray-600">
              <MessageCircle className="h-4 w-4 mr-1" />
              <span>{book.totalReviews} review{book.totalReviews !== 1 ? 's' : ''}</span>
            </div>

            {book.publishedYear && (
              <div className="flex items-center text-gray-600">
                <Calendar className="h-4 w-4 mr-1" />
                <span>{book.publishedYear}</span>
              </div>
            )}
          </div>

          {/* Genres */}
          {book.genres.length > 0 && (
            <div className="flex flex-wrap gap-2 mb-6">
              {book.genres.map((genre) => (
                <span
                  key={genre}
                  className="px-3 py-1 text-sm font-medium text-primary-700 bg-primary-100 rounded-full"
                >
                  {genre}
                </span>
              ))}
            </div>
          )}

          {/* Description */}
          {book.description && (
            <div className="mb-6">
              <h3 className="text-lg font-semibold text-gray-900 mb-2">
                About this book
              </h3>
              <div className="prose prose-sm max-w-none text-gray-700">
                <p>{displayDescription}</p>
                {shouldTruncateDescription && (
                  <button
                    onClick={() => setIsDescriptionExpanded(!isDescriptionExpanded)}
                    className="text-primary-600 hover:text-primary-700 font-medium mt-2"
                  >
                    {isDescriptionExpanded ? 'Show less' : 'Read more'}
                  </button>
                )}
              </div>
            </div>
          )}

          {/* User Review Status */}
          {book.userReview ? (
            <div className="bg-blue-50 border border-blue-200 rounded-lg p-4 mb-6">
              <div className="flex items-center justify-between">
                <div>
                  <p className="text-blue-800 font-medium">You've reviewed this book</p>
                  <div className="flex items-center mt-1">
                    <StarRating rating={book.userReview.rating} size="sm" />
                    <span className="ml-2 text-sm text-blue-600">
                      Your rating: {book.userReview.rating}/5
                    </span>
                  </div>
                </div>
                <button className="text-blue-600 hover:text-blue-700 font-medium">
                  Edit Review
                </button>
              </div>
            </div>
          ) : (
            onWriteReview && (
              <button
                onClick={onWriteReview}
                className="w-full md:w-auto inline-flex items-center px-6 py-3 border border-transparent text-base font-medium rounded-md shadow-sm text-white bg-primary-600 hover:bg-primary-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500 mb-6"
              >
                Write a Review
              </button>
            )
          )}

          {/* Additional Info */}
          <div className="text-sm text-gray-500">
            <p>Added to ReadCircle on {formatDate(book.createdAt)}</p>
          </div>
        </div>
      </div>
    </div>
  );
};