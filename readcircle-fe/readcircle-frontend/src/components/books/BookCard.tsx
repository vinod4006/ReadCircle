import React from 'react';
import { Link } from 'react-router-dom';
import { Heart, MessageCircle, Calendar, Loader2 } from 'lucide-react';
import { Book } from '../../types/book';
import { StarRating } from '../reviews/StarRating';
import { formatGenres, truncateText } from '../../utils/formatters';
import { cn } from '../../utils/cn';

interface BookCardProps {
  book: Book;
  showFavoriteButton?: boolean;
  isFavorite?: boolean;
  onFavoriteToggle?: (bookId: string) => void;
  isToggling?: boolean;
  className?: string;
}

export const BookCard: React.FC<BookCardProps> = ({
  book,
  showFavoriteButton = false,
  isFavorite = false,
  onFavoriteToggle,
  isToggling = false,
  className,
}) => {
  const handleFavoriteClick = (e: React.MouseEvent) => {
    e.preventDefault();
    e.stopPropagation();
    if (onFavoriteToggle && !isToggling) {
      onFavoriteToggle(book.bookId);
    }
  };

  return (
    <Link
      to={`/books/${book.bookId}`}
      className={cn(
        'group bg-white rounded-lg shadow-sm border border-gray-200 hover:shadow-md transition-shadow duration-200 overflow-hidden',
        className
      )}
    >
      <div className="relative">
        {/* Book Cover */}
        <div className="aspect-[3/4] bg-gray-100 overflow-hidden">
          {book.coverImageUrl ? (
            <img
              src={book.coverImageUrl}
              alt={`Cover of ${book.title}`}
              className="w-full h-full object-cover group-hover:scale-105 transition-transform duration-200"
              loading="lazy"
            />
          ) : (
            <div className="w-full h-full flex items-center justify-center bg-gradient-to-br from-primary-100 to-primary-200">
              <div className="text-center p-4">
                <div className="text-primary-600 text-xs font-medium mb-1">
                  {formatGenres(book.genres.slice(0, 2))}
                </div>
                <div className="text-primary-800 text-sm font-semibold leading-tight">
                  {truncateText(book.title, 40)}
                </div>
              </div>
            </div>
          )}
        </div>

        {/* Favorite Button */}
        {showFavoriteButton && (
          <button
            onClick={handleFavoriteClick}
            disabled={isToggling}
            className={cn(
              'absolute top-2 right-2 p-2 rounded-full shadow-sm transition-colors disabled:opacity-50',
              isFavorite
                ? 'bg-red-100 text-red-600 hover:bg-red-200'
                : 'bg-white text-gray-400 hover:text-red-500 hover:bg-red-50'
            )}
            title={isFavorite ? 'Remove from favorites' : 'Add to favorites'}
          >
            {isToggling ? (
              <Loader2 className="h-4 w-4 animate-spin" />
            ) : (
              <Heart
                className={cn(
                  'h-4 w-4',
                  isFavorite && 'fill-current'
                )}
              />
            )}
          </button>
        )}

        {/* Rating Badge */}
        {book.averageRating > 0 && (
          <div className="absolute bottom-2 left-2 bg-white/90 backdrop-blur-sm rounded-full px-2 py-1 flex items-center space-x-1">
            <StarRating rating={book.averageRating} size="sm" />
          </div>
        )}
      </div>

      {/* Book Info */}
      <div className="p-4">
        <h3 className="font-semibold text-gray-900 line-clamp-2 mb-1 group-hover:text-primary-600 transition-colors">
          {book.title}
        </h3>
        
        <p className="text-sm text-gray-600 mb-2">
          by {book.author}
        </p>

        {/* Genres */}
        {book.genres.length > 0 && (
          <div className="flex flex-wrap gap-1 mb-3">
            {book.genres.slice(0, 3).map((genre) => (
              <span
                key={genre}
                className="inline-block px-2 py-1 text-xs font-medium text-primary-700 bg-primary-100 rounded-full"
              >
                {genre}
              </span>
            ))}
            {book.genres.length > 3 && (
              <span className="inline-block px-2 py-1 text-xs font-medium text-gray-500 bg-gray-100 rounded-full">
                +{book.genres.length - 3}
              </span>
            )}
          </div>
        )}

        {/* Description */}
        {book.description && (
          <p className="text-sm text-gray-600 line-clamp-2 mb-3">
            {book.description}
          </p>
        )}

        {/* Metadata */}
        <div className="flex items-center justify-between text-xs text-gray-500">
          <div className="flex items-center space-x-3">
            {book.publishedYear && (
              <div className="flex items-center space-x-1">
                <Calendar className="h-3 w-3" />
                <span>{book.publishedYear}</span>
              </div>
            )}
            
            {book.totalReviews > 0 && (
              <div className="flex items-center space-x-1">
                <MessageCircle className="h-3 w-3" />
                <span>{book.totalReviews} review{book.totalReviews !== 1 ? 's' : ''}</span>
              </div>
            )}
          </div>
        </div>
      </div>
    </Link>
  );
};