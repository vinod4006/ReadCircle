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