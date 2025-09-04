# Task 012: Book Components Implementation

## Objective
Implement book-related components including book cards, book grid, search functionality, filters, and detailed book view with reviews integration.

## Prerequisites
- Task 011 completed
- Authentication components working
- API services ready for books

## Tasks

### 12.1 Create Book Service Hooks

#### src/hooks/useBooks.ts
```typescript
import { useQuery, useInfiniteQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { booksService } from '../services/books';
import { BookSearchRequest, Book, BookDetail } from '../types/book';
import { toast } from 'react-hot-toast';

export const useBooks = (searchRequest: BookSearchRequest) => {
  return useQuery({
    queryKey: ['books', searchRequest],
    queryFn: () => booksService.getBooks(searchRequest),
    keepPreviousData: true,
    staleTime: 5 * 60 * 1000, // 5 minutes
  });
};

export const useInfiniteBooks = (searchRequest: Omit<BookSearchRequest, 'page'>) => {
  return useInfiniteQuery({
    queryKey: ['books-infinite', searchRequest],
    queryFn: ({ pageParam = 1 }) =>
      booksService.getBooks({ ...searchRequest, page: pageParam }),
    getNextPageParam: (lastPage) => {
      return lastPage.hasNextPage ? lastPage.page + 1 : undefined;
    },
    staleTime: 5 * 60 * 1000,
  });
};

export const useBook = (bookId: string) => {
  return useQuery({
    queryKey: ['book', bookId],
    queryFn: () => booksService.getBookById(bookId),
    enabled: !!bookId,
    staleTime: 10 * 60 * 1000, // 10 minutes
  });
};

export const useGenres = () => {
  return useQuery({
    queryKey: ['genres'],
    queryFn: booksService.getGenres,
    staleTime: 60 * 60 * 1000, // 1 hour
  });
};

export const useFavoriteBook = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async ({ bookId, action }: { bookId: string; action: 'add' | 'remove' }) => {
      // Implementation will be added when user service is ready
      throw new Error('Not implemented yet');
    },
    onSuccess: (_, { action }) => {
      toast.success(action === 'add' ? 'Added to favorites' : 'Removed from favorites');
      // Invalidate related queries
      queryClient.invalidateQueries({ queryKey: ['user-favorites'] });
      queryClient.invalidateQueries({ queryKey: ['book'] });
    },
    onError: (error: any) => {
      toast.error(error.message || 'Failed to update favorites');
    },
  });
};
```

### 12.2 Create Star Rating Component

#### src/components/reviews/StarRating.tsx
```typescript
import React from 'react';
import { Star } from 'lucide-react';
import { cn } from '../../utils/cn';

interface StarRatingProps {
  rating: number;
  maxRating?: number;
  size?: 'sm' | 'md' | 'lg';
  interactive?: boolean;
  onRatingChange?: (rating: number) => void;
  className?: string;
}

export const StarRating: React.FC<StarRatingProps> = ({
  rating,
  maxRating = 5,
  size = 'md',
  interactive = false,
  onRatingChange,
  className,
}) => {
  const sizeClasses = {
    sm: 'h-3 w-3',
    md: 'h-4 w-4',
    lg: 'h-5 w-5',
  };

  const handleClick = (selectedRating: number) => {
    if (interactive && onRatingChange) {
      onRatingChange(selectedRating);
    }
  };

  return (
    <div className={cn('flex items-center space-x-0.5', className)}>
      {Array.from({ length: maxRating }, (_, index) => {
        const starValue = index + 1;
        const isFilled = starValue <= rating;
        const isHalfFilled = starValue - 0.5 <= rating && starValue > rating;

        return (
          <button
            key={index}
            type="button"
            onClick={() => handleClick(starValue)}
            disabled={!interactive}
            className={cn(
              'relative',
              interactive && 'hover:scale-110 transition-transform cursor-pointer',
              !interactive && 'cursor-default'
            )}
          >
            <Star
              className={cn(
                sizeClasses[size],
                isFilled
                  ? 'text-yellow-400 fill-yellow-400'
                  : 'text-gray-300 fill-transparent',
                interactive && 'hover:text-yellow-400'
              )}
            />
            {isHalfFilled && (
              <Star
                className={cn(
                  'absolute top-0 left-0 text-yellow-400 fill-yellow-400',
                  sizeClasses[size]
                )}
                style={{
                  clipPath: 'polygon(0 0, 50% 0, 50% 100%, 0 100%)',
                }}
              />
            )}
          </button>
        );
      })}
      {!interactive && (
        <span className="ml-1 text-sm text-gray-600">
          {rating.toFixed(1)}
        </span>
      )}
    </div>
  );
};

export const StarRatingInput: React.FC<{
  value: number;
  onChange: (rating: number) => void;
  size?: 'sm' | 'md' | 'lg';
  required?: boolean;
}> = ({ value, onChange, size = 'md', required = false }) => {
  return (
    <div className="flex items-center space-x-1">
      <StarRating
        rating={value}
        interactive
        onRatingChange={onChange}
        size={size}
      />
      <span className="ml-2 text-sm text-gray-600">
        {value > 0 ? `${value} star${value !== 1 ? 's' : ''}` : required ? 'Required' : 'No rating'}
      </span>
    </div>
  );
};
```

### 12.3 Create Book Card Component

#### src/components/books/BookCard.tsx
```typescript
import React from 'react';
import { Link } from 'react-router-dom';
import { Heart, MessageCircle, Calendar } from 'lucide-react';
import { Book } from '../../types/book';
import { StarRating } from '../reviews/StarRating';
import { formatGenres, truncateText } from '../../utils/formatters';
import { cn } from '../../utils/cn';

interface BookCardProps {
  book: Book;
  showFavoriteButton?: boolean;
  isFavorite?: boolean;
  onFavoriteToggle?: (bookId: string) => void;
  className?: string;
}

export const BookCard: React.FC<BookCardProps> = ({
  book,
  showFavoriteButton = false,
  isFavorite = false,
  onFavoriteToggle,
  className,
}) => {
  const handleFavoriteClick = (e: React.MouseEvent) => {
    e.preventDefault();
    e.stopPropagation();
    if (onFavoriteToggle) {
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
            className={cn(
              'absolute top-2 right-2 p-2 rounded-full shadow-sm transition-colors',
              isFavorite
                ? 'bg-red-100 text-red-600 hover:bg-red-200'
                : 'bg-white text-gray-400 hover:text-red-500 hover:bg-red-50'
            )}
          >
            <Heart
              className={cn(
                'h-4 w-4',
                isFavorite && 'fill-current'
              )}
            />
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
```

### 12.4 Create Book Grid Component

#### src/components/books/BookGrid.tsx
```typescript
import React from 'react';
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
          onFavoriteToggle={onFavoriteToggle}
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
```

### 12.5 Create Book Search Component

#### src/components/books/BookSearch.tsx
```typescript
import React, { useState, useEffect } from 'react';
import { useSearchParams, useNavigate } from 'react-router-dom';
import { Search, Filter, X } from 'lucide-react';
import { BookSortBy, SortDirection } from '../../types/book';
import { cn } from '../../utils/cn';

interface BookSearchProps {
  onSearchChange?: (search: string) => void;
  onSortChange?: (sortBy: BookSortBy, direction: SortDirection) => void;
  onFiltersToggle?: () => void;
  showFilters?: boolean;
  className?: string;
}

export const BookSearch: React.FC<BookSearchProps> = ({
  onSearchChange,
  onSortChange,
  onFiltersToggle,
  showFilters = false,
  className,
}) => {
  const [searchParams, setSearchParams] = useSearchParams();
  const navigate = useNavigate();
  const [searchValue, setSearchValue] = useState(searchParams.get('search') || '');
  const [sortBy, setSortBy] = useState<BookSortBy>(
    (searchParams.get('sortBy') as BookSortBy) || BookSortBy.Title
  );
  const [sortDirection, setSortDirection] = useState<SortDirection>(
    (searchParams.get('sortDirection') as SortDirection) || SortDirection.Ascending
  );

  useEffect(() => {
    setSearchValue(searchParams.get('search') || '');
  }, [searchParams]);

  const handleSearch = (e: React.FormEvent) => {
    e.preventDefault();
    const newParams = new URLSearchParams(searchParams);
    
    if (searchValue.trim()) {
      newParams.set('search', searchValue.trim());
    } else {
      newParams.delete('search');
    }
    
    newParams.set('page', '1'); // Reset to first page
    setSearchParams(newParams);
    
    if (onSearchChange) {
      onSearchChange(searchValue.trim());
    }
  };

  const handleSortChange = (newSortBy: BookSortBy) => {
    let newDirection = SortDirection.Ascending;
    
    // Toggle direction if same sort field
    if (newSortBy === sortBy) {
      newDirection = sortDirection === SortDirection.Ascending 
        ? SortDirection.Descending 
        : SortDirection.Ascending;
    }
    
    setSortBy(newSortBy);
    setSortDirection(newDirection);
    
    const newParams = new URLSearchParams(searchParams);
    newParams.set('sortBy', newSortBy);
    newParams.set('sortDirection', newDirection);
    newParams.set('page', '1');
    setSearchParams(newParams);
    
    if (onSortChange) {
      onSortChange(newSortBy, newDirection);
    }
  };

  const clearSearch = () => {
    setSearchValue('');
    const newParams = new URLSearchParams(searchParams);
    newParams.delete('search');
    newParams.set('page', '1');
    setSearchParams(newParams);
    
    if (onSearchChange) {
      onSearchChange('');
    }
  };

  return (
    <div className={cn('space-y-4', className)}>
      {/* Search Bar */}
      <form onSubmit={handleSearch} className="flex space-x-2">
        <div className="flex-1 relative">
          <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none">
            <Search className="h-5 w-5 text-gray-400" />
          </div>
          <input
            type="text"
            placeholder="Search books, authors, genres..."
            value={searchValue}
            onChange={(e) => setSearchValue(e.target.value)}
            className="input-field pl-10 pr-10"
          />
          {searchValue && (
            <button
              type="button"
              onClick={clearSearch}
              className="absolute inset-y-0 right-0 pr-3 flex items-center"
            >
              <X className="h-4 w-4 text-gray-400 hover:text-gray-600" />
            </button>
          )}
        </div>
        
        <button type="submit" className="btn-primary px-6">
          Search
        </button>
        
        {onFiltersToggle && (
          <button
            type="button"
            onClick={onFiltersToggle}
            className={cn(
              'btn-outline flex items-center space-x-2',
              showFilters && 'bg-primary-50'
            )}
          >
            <Filter className="h-4 w-4" />
            <span>Filters</span>
          </button>
        )}
      </form>

      {/* Sort Options */}
      <div className="flex flex-wrap items-center gap-2">
        <span className="text-sm font-medium text-gray-700">Sort by:</span>
        
        {Object.values(BookSortBy).map((option) => (
          <button
            key={option}
            onClick={() => handleSortChange(option)}
            className={cn(
              'px-3 py-1 text-sm rounded-full transition-colors',
              sortBy === option
                ? 'bg-primary-100 text-primary-700 font-medium'
                : 'bg-gray-100 text-gray-600 hover:bg-gray-200'
            )}
          >
            {option.charAt(0).toUpperCase() + option.slice(1)}
            {sortBy === option && (
              <span className="ml-1">
                {sortDirection === SortDirection.Ascending ? '?' : '?'}
              </span>
            )}
          </button>
        ))}
      </div>
    </div>
  );
};
```

### 12.6 Create Book Filters Component

#### src/components/books/BookFilters.tsx
```typescript
import React, { useState, useEffect } from 'react';
import { useSearchParams } from 'react-router-dom';
import { X, Calendar, Star } from 'lucide-react';
import { useGenres } from '../../hooks/useBooks';
import { cn } from '../../utils/cn';

interface BookFiltersProps {
  isOpen?: boolean;
  onClose?: () => void;
  className?: string;
}

export const BookFilters: React.FC<BookFiltersProps> = ({
  isOpen = true,
  onClose,
  className,
}) => {
  const [searchParams, setSearchParams] = useSearchParams();
  const { data: genres = [], isLoading: genresLoading } = useGenres();
  
  const [selectedGenres, setSelectedGenres] = useState<string[]>(
    searchParams.getAll('genres') || []
  );
  const [minRating, setMinRating] = useState<number>(
    parseFloat(searchParams.get('minRating') || '0')
  );
  const [minYear, setMinYear] = useState<number>(
    parseInt(searchParams.get('minYear') || '0') || 0
  );
  const [maxYear, setMaxYear] = useState<number>(
    parseInt(searchParams.get('maxYear') || '0') || new Date().getFullYear()
  );

  useEffect(() => {
    setSelectedGenres(searchParams.getAll('genres') || []);
    setMinRating(parseFloat(searchParams.get('minRating') || '0'));
    setMinYear(parseInt(searchParams.get('minYear') || '0') || 0);
    setMaxYear(parseInt(searchParams.get('maxYear') || '0') || new Date().getFullYear());
  }, [searchParams]);

  const applyFilters = () => {
    const newParams = new URLSearchParams(searchParams);
    
    // Clear existing genre params
    newParams.delete('genres');
    selectedGenres.forEach(genre => newParams.append('genres', genre));
    
    if (minRating > 0) {
      newParams.set('minRating', minRating.toString());
    } else {
      newParams.delete('minRating');
    }
    
    if (minYear > 0) {
      newParams.set('minYear', minYear.toString());
    } else {
      newParams.delete('minYear');
    }
    
    if (maxYear < new Date().getFullYear()) {
      newParams.set('maxYear', maxYear.toString());
    } else {
      newParams.delete('maxYear');
    }
    
    newParams.set('page', '1'); // Reset to first page
    setSearchParams(newParams);
  };

  const clearFilters = () => {
    const newParams = new URLSearchParams(searchParams);
    newParams.delete('genres');
    newParams.delete('minRating');
    newParams.delete('minYear');
    newParams.delete('maxYear');
    newParams.set('page', '1');
    setSearchParams(newParams);
    
    setSelectedGenres([]);
    setMinRating(0);
    setMinYear(0);
    setMaxYear(new Date().getFullYear());
  };

  const toggleGenre = (genre: string) => {
    setSelectedGenres(prev =>
      prev.includes(genre)
        ? prev.filter(g => g !== genre)
        : [...prev, genre]
    );
  };

  const hasActiveFilters = selectedGenres.length > 0 || minRating > 0 || minYear > 0 || maxYear < new Date().getFullYear();

  if (!isOpen) return null;

  return (
    <div className={cn('bg-white border border-gray-200 rounded-lg p-6', className)}>
      {/* Header */}
      <div className="flex items-center justify-between mb-6">
        <h3 className="text-lg font-semibold text-gray-900">Filters</h3>
        {onClose && (
          <button
            onClick={onClose}
            className="p-1 hover:bg-gray-100 rounded"
          >
            <X className="h-5 w-5 text-gray-400" />
          </button>
        )}
      </div>

      <div className="space-y-6">
        {/* Genres */}
        <div>
          <h4 className="text-sm font-medium text-gray-900 mb-3">Genres</h4>
          {genresLoading ? (
            <div className="space-y-2">
              {Array.from({ length: 6 }).map((_, index) => (
                <div key={index} className="h-4 bg-gray-200 rounded animate-pulse"></div>
              ))}
            </div>
          ) : (
            <div className="space-y-2 max-h-40 overflow-y-auto">
              {genres.map((genre) => (
                <label key={genre} className="flex items-center">
                  <input
                    type="checkbox"
                    checked={selectedGenres.includes(genre)}
                    onChange={() => toggleGenre(genre)}
                    className="rounded border-gray-300 text-primary-600 focus:ring-primary-500"
                  />
                  <span className="ml-2 text-sm text-gray-700">{genre}</span>
                </label>
              ))}
            </div>
          )}
        </div>

        {/* Minimum Rating */}
        <div>
          <h4 className="text-sm font-medium text-gray-900 mb-3 flex items-center">
            <Star className="h-4 w-4 mr-1" />
            Minimum Rating
          </h4>
          <div className="space-y-2">
            {[0, 3, 3.5, 4, 4.5].map((rating) => (
              <label key={rating} className="flex items-center">
                <input
                  type="radio"
                  name="minRating"
                  checked={minRating === rating}
                  onChange={() => setMinRating(rating)}
                  className="border-gray-300 text-primary-600 focus:ring-primary-500"
                />
                <span className="ml-2 text-sm text-gray-700">
                  {rating === 0 ? 'Any rating' : `${rating}+ stars`}
                </span>
              </label>
            ))}
          </div>
        </div>

        {/* Publication Year */}
        <div>
          <h4 className="text-sm font-medium text-gray-900 mb-3 flex items-center">
            <Calendar className="h-4 w-4 mr-1" />
            Publication Year
          </h4>
          <div className="space-y-3">
            <div>
              <label className="block text-xs text-gray-600 mb-1">From</label>
              <input
                type="number"
                min="1900"
                max={new Date().getFullYear()}
                value={minYear || ''}
                onChange={(e) => setMinYear(parseInt(e.target.value) || 0)}
                placeholder="1900"
                className="input-field text-sm"
              />
            </div>
            <div>
              <label className="block text-xs text-gray-600 mb-1">To</label>
              <input
                type="number"
                min="1900"
                max={new Date().getFullYear()}
                value={maxYear || ''}
                onChange={(e) => setMaxYear(parseInt(e.target.value) || new Date().getFullYear())}
                placeholder={new Date().getFullYear().toString()}
                className="input-field text-sm"
              />
            </div>
          </div>
        </div>
      </div>

      {/* Actions */}
      <div className="flex space-x-3 mt-6 pt-6 border-t border-gray-200">
        <button
          onClick={applyFilters}
          className="flex-1 btn-primary"
        >
          Apply Filters
        </button>
        {hasActiveFilters && (
          <button
            onClick={clearFilters}
            className="btn-outline"
          >
            Clear
          </button>
        )}
      </div>
    </div>
  );
};
```

### 12.7 Create Book Details Component

#### src/components/books/BookDetails.tsx
```typescript
import React, { useState } from 'react';
import { Heart, Share2, Calendar, Users, Star, MessageCircle } from 'lucide-react';
import { BookDetail } from '../../types/book';
import { StarRating } from '../reviews/StarRating';
import { formatDate, formatGenres } from '../../utils/formatters';
import { cn } from '../../utils/cn';

interface BookDetailsProps {
  book: BookDetail;
  isFavorite?: boolean;
  onFavoriteToggle?: () => void;
  onWriteReview?: () => void;
  className?: string;
}

export const BookDetails: React.FC<BookDetailsProps> = ({
  book,
  isFavorite = false,
  onFavoriteToggle,
  onWriteReview,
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
    // You might want to show a toast notification here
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
                className={cn(
                  'p-2 rounded-full transition-colors',
                  isFavorite
                    ? 'bg-red-100 text-red-600 hover:bg-red-200'
                    : 'bg-gray-100 text-gray-400 hover:text-red-500 hover:bg-red-50'
                )}
              >
                <Heart className={cn('h-5 w-5', isFavorite && 'fill-current')} />
              </button>
              
              <button
                onClick={handleShare}
                className="p-2 rounded-full bg-gray-100 text-gray-400 hover:text-gray-600 hover:bg-gray-200 transition-colors"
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
                className="w-full md:w-auto btn-primary mb-6"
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
```

### 12.8 Create Books Page

#### src/pages/BooksPage.tsx
```typescript
import React, { useState, useCallback } from 'react';
import { useSearchParams } from 'react-router-dom';
import { BookGrid } from '../components/books/BookGrid';
import { BookSearch } from '../components/books/BookSearch';
import { BookFilters } from '../components/books/BookFilters';
import { useBooks } from '../hooks/useBooks';
import { BookSearchRequest, BookSortBy, SortDirection } from '../types/book';
import { PAGINATION } from '../utils/constants';

const BooksPage: React.FC = () => {
  const [searchParams] = useSearchParams();
  const [showFilters, setShowFilters] = useState(false);

  // Parse search parameters
  const searchRequest: BookSearchRequest = {
    page: parseInt(searchParams.get('page') || '1'),
    pageSize: PAGINATION.DEFAULT_PAGE_SIZE,
    search: searchParams.get('search') || undefined,
    genres: searchParams.getAll('genres') || undefined,
    sortBy: (searchParams.get('sortBy') as BookSortBy) || BookSortBy.Title,
    sortDirection: (searchParams.get('sortDirection') as SortDirection) || SortDirection.Ascending,
    minRating: searchParams.get('minRating') ? parseFloat(searchParams.get('minRating')!) : undefined,
    minYear: searchParams.get('minYear') ? parseInt(searchParams.get('minYear')!) : undefined,
    maxYear: searchParams.get('maxYear') ? parseInt(searchParams.get('maxYear')!) : undefined,
  };

  const { data, isLoading, error } = useBooks(searchRequest);

  const handleFiltersToggle = useCallback(() => {
    setShowFilters(!showFilters);
  }, [showFilters]);

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
      {/* Page Header */}
      <div className="mb-8">
        <h1 className="text-3xl font-bold text-gray-900 mb-2">
          Discover Books
        </h1>
        <p className="text-gray-600">
          Explore our collection of books and find your next great read
        </p>
      </div>

      {/* Search and Filters */}
      <div className="mb-8">
        <BookSearch
          onFiltersToggle={handleFiltersToggle}
          showFilters={showFilters}
        />
      </div>

      <div className="lg:grid lg:grid-cols-4 lg:gap-8">
        {/* Filters Sidebar */}
        <div className={`lg:col-span-1 ${showFilters ? 'block' : 'hidden lg:block'}`}>
          <div className="sticky top-24">
            <BookFilters
              isOpen={true}
              onClose={() => setShowFilters(false)}
            />
          </div>
        </div>

        {/* Books Grid */}
        <div className="lg:col-span-3">
          {/* Results Info */}
          {data && (
            <div className="mb-6 flex items-center justify-between">
              <p className="text-gray-600">
                Showing {((data.page - 1) * data.pageSize) + 1} to{' '}
                {Math.min(data.page * data.pageSize, data.totalCount)} of{' '}
                {data.totalCount} books
              </p>
            </div>
          )}

          {/* Book Grid */}
          <BookGrid
            books={data?.data || []}
            isLoading={isLoading}
            error={error ? 'Failed to load books' : null}
          />

          {/* Pagination */}
          {data && data.totalPages > 1 && (
            <div className="mt-8 flex justify-center">
              <nav className="flex items-center space-x-2">
                {/* Pagination implementation would go here */}
                <div className="text-sm text-gray-600">
                  Page {data.page} of {data.totalPages}
                </div>
              </nav>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};

export default BooksPage;
```

## Acceptance Criteria
- [ ] Book card component displaying cover, title, author, rating, and genres
- [ ] Book grid with responsive layout and loading states
- [ ] Search functionality with URL parameter synchronization
- [ ] Advanced filters for genres, rating, and publication year
- [ ] Sorting options with ascending/descending toggle
- [ ] Book details component with comprehensive information
- [ ] Star rating component for display and input
- [ ] Favorite button functionality (prepared for user service integration)
- [ ] Responsive design working on mobile and desktop
- [ ] Loading states and error handling throughout

## Next Task
Task 013: Review Components Implementation

## Estimated Time
5-6 hours