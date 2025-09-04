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