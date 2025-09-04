import React, { useState } from 'react';
import { Book } from '../../types/book';
import { BookCard } from './BookCard';
import { Loading } from '../common/Loading';
import { cn } from '../../utils/cn';

interface BookGridProps {
  books: Book[];
  isLoading?: boolean;
  error?: string | null;
  showFavoriteButtons?: boolean;
  favoriteBookIds?: string[];
  onFavoriteToggle?: (bookId: string) => void;
  className?: string;
}

export const BookGrid: React.FC<BookGridProps> = ({
  books,
  isLoading = false,
  error = null,
  showFavoriteButtons = false,
  favoriteBookIds = [],
  onFavoriteToggle,
  className,
}) => {
  const [togglingFavorites, setTogglingFavorites] = useState<Set<string>>(new Set());

  const handleFavoriteToggle = async (bookId: string) => {
    if (!onFavoriteToggle) return;
    
    setTogglingFavorites(prev => new Set(prev).add(bookId));
    
    try {
      await onFavoriteToggle(bookId);
    } finally {
      setTogglingFavorites(prev => {
        const newSet = new Set(prev);
        newSet.delete(bookId);
        return newSet;
      });
    }
  };

  if (error) {
    return (
      <div className="text-center py-12">
        <div className="text-red-600 mb-2">Error loading books</div>
        <p className="text-gray-600">{error}</p>
      </div>
    );
  }

  if (isLoading && books.length === 0) {
    return (
      <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5 gap-4">
        {Array.from({ length: 10 }).map((_, index) => (
          <div key={index} className="animate-pulse">
            <div className="aspect-[3/4] bg-gray-200 rounded-lg mb-3"></div>
            <div className="h-4 bg-gray-200 rounded mb-2"></div>
            <div className="h-3 bg-gray-200 rounded w-3/4 mb-2"></div>
            <div className="h-3 bg-gray-200 rounded w-1/2"></div>
          </div>
        ))}
      </div>
    );
  }

  if (books.length === 0) {
    return (
      <div className="text-center py-12">
        <div className="text-gray-400 mb-2">No books found</div>
        <p className="text-gray-600">Try adjusting your search criteria</p>
      </div>
    );
  }

  return (
    <div className={cn(
      'grid grid-cols-2 md:grid-cols-3 lg:grid-cols-4 xl:grid-cols-5 gap-4',
      className
    )}>
      {books.map((book) => (
        <BookCard
          key={book.bookId}
          book={book}
          showFavoriteButton={showFavoriteButtons}
          isFavorite={favoriteBookIds.includes(book.bookId)}
          onFavoriteToggle={handleFavoriteToggle}
          isToggling={togglingFavorites.has(book.bookId)}
        />
      ))}
      
      {isLoading && (
        <>
          {Array.from({ length: 5 }).map((_, index) => (
            <div key={`loading-${index}`} className="animate-pulse">
              <div className="aspect-[3/4] bg-gray-200 rounded-lg mb-3"></div>
              <div className="h-4 bg-gray-200 rounded mb-2"></div>
              <div className="h-3 bg-gray-200 rounded w-3/4 mb-2"></div>
              <div className="h-3 bg-gray-200 rounded w-1/2"></div>
            </div>
          ))}
        </>
      )}
    </div>
  );
};