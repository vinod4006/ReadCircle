import React, { useState, useCallback } from 'react';
import { useSearchParams } from 'react-router-dom';
import { BookGrid } from '../components/books/BookGrid';
import { BookSearch } from '../components/books/BookSearch';
import { BookFilters } from '../components/books/BookFilters';
import { useBooks } from '../hooks/useBooks';
import { useFavorites, useToggleFavorite } from '../hooks/useUser';
import { authStore } from '../store/authStore';
import { BookSearchRequest, BookSortBy, SortDirection } from '../types/book';
import { PAGINATION } from '../utils/constants';

const BooksPage: React.FC = () => {
  const [searchParams] = useSearchParams();
  const [showFilters, setShowFilters] = useState(false);
  const { isAuthenticated } = authStore();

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

  // Queries
  const { data, isLoading, error } = useBooks(searchRequest);
  const { data: favorites } = useFavorites();

  // Mutations
  const toggleFavoriteMutation = useToggleFavorite();

  const handleFiltersToggle = useCallback(() => {
    setShowFilters(!showFilters);
  }, [showFilters]);

  const handleFavoriteToggle = useCallback((bookId: string) => {
    if (!isAuthenticated) {
      // TODO: Show login modal or redirect to login
      return;
    }

    const isFavorite = favorites?.some(book => book.bookId === bookId) || false;
    toggleFavoriteMutation.mutate({ bookId, isFavorite });
  }, [isAuthenticated, favorites, toggleFavoriteMutation]);

  // Get favorite book IDs for easy lookup
  const favoriteBookIds = favorites?.map(book => book.bookId) || [];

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
            showFavoriteButtons={isAuthenticated}
            favoriteBookIds={favoriteBookIds}
            onFavoriteToggle={handleFavoriteToggle}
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