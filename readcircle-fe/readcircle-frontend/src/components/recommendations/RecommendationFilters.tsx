import React, { useState } from 'react';
import { Filter, X } from 'lucide-react';

import { RecommendationType } from '../../types/recommendation';
import { useGenres } from '../../hooks/useBooks';
import { cn } from '../../utils/cn';

interface RecommendationFiltersProps {
  selectedType: RecommendationType;
  selectedGenres: string[];
  minRating: number;
  count: number;
  onTypeChange: (type: RecommendationType) => void;
  onGenresChange: (genres: string[]) => void;
  onMinRatingChange: (rating: number) => void;
  onCountChange: (count: number) => void;
  onReset: () => void;
  isOpen?: boolean;
  onClose?: () => void;
  className?: string;
}

const algorithmOptions = [
  { value: RecommendationType.Mixed, label: 'Mixed (Best)', description: 'Combines all algorithms for optimal results' },
  { value: RecommendationType.LLM, label: 'AI-Powered', description: 'Personalized recommendations using advanced AI' },
  { value: RecommendationType.Collaborative, label: 'Collaborative', description: 'Based on similar users\' preferences' },
  { value: RecommendationType.ContentBased, label: 'Content-Based', description: 'Based on books you\'ve liked' },
  { value: RecommendationType.TopRated, label: 'Top Rated', description: 'Highest rated books overall' },
];

const countOptions = [5, 10, 15, 20, 25];
const ratingOptions = [0, 3.0, 3.5, 4.0, 4.5];

export const RecommendationFilters: React.FC<RecommendationFiltersProps> = ({
  selectedType,
  selectedGenres,
  minRating,
  count,
  onTypeChange,
  onGenresChange,
  onMinRatingChange,
  onCountChange,
  onReset,
  isOpen = true,
  onClose,
  className,
}) => {
  const { data: genres = [] } = useGenres();

  const handleGenreToggle = (genre: string) => {
    if (selectedGenres.includes(genre)) {
      onGenresChange(selectedGenres.filter(g => g !== genre));
    } else {
      onGenresChange([...selectedGenres, genre]);
    }
  };

  if (!isOpen) return null;

  return (
    <div className={cn('bg-white rounded-lg border border-gray-200 p-6', className)}>
      {/* Header */}
      <div className="flex items-center justify-between mb-6">
        <div className="flex items-center">
          <Filter className="h-5 w-5 text-gray-400 mr-2" />
          <h3 className="text-lg font-semibold text-gray-900">Filters</h3>
        </div>
        
        <div className="flex items-center space-x-2">
          <button
            onClick={onReset}
            className="text-sm text-gray-500 hover:text-gray-700"
          >
            Reset
          </button>
          {onClose && (
            <button
              onClick={onClose}
              className="p-1 text-gray-400 hover:text-gray-600 lg:hidden"
            >
              <X className="h-4 w-4" />
            </button>
          )}
        </div>
      </div>

      <div className="space-y-6">
        {/* Algorithm Type */}
        <div>
          <label className="block text-sm font-medium text-gray-700 mb-3">
            Recommendation Algorithm
          </label>
          <div className="space-y-2">
            {algorithmOptions.map((option) => (
              <label key={option.value} className="flex items-start">
                <input
                  type="radio"
                  name="algorithm"
                  value={option.value}
                  checked={selectedType === option.value}
                  onChange={() => onTypeChange(option.value)}
                  className="mt-1 h-4 w-4 text-primary-600 border-gray-300 focus:ring-primary-500"
                />
                <div className="ml-3">
                  <div className="text-sm font-medium text-gray-900">{option.label}</div>
                  <div className="text-xs text-gray-500">{option.description}</div>
                </div>
              </label>
            ))}
          </div>
        </div>

        {/* Number of Recommendations */}
        <div>
          <label className="block text-sm font-medium text-gray-700 mb-3">
            Number of Recommendations
          </label>
          <select
            value={count}
            onChange={(e) => onCountChange(Number(e.target.value))}
            className="w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-primary-500 focus:border-primary-500"
          >
            {countOptions.map((option) => (
              <option key={option} value={option}>
                {option} books
              </option>
            ))}
          </select>
        </div>

        {/* Minimum Rating */}
        <div>
          <label className="block text-sm font-medium text-gray-700 mb-3">
            Minimum Rating
          </label>
          <select
            value={minRating}
            onChange={(e) => onMinRatingChange(Number(e.target.value))}
            className="w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm focus:outline-none focus:ring-primary-500 focus:border-primary-500"
          >
            <option value={0}>Any rating</option>
            {ratingOptions.slice(1).map((rating) => (
              <option key={rating} value={rating}>
                {rating}+ stars
              </option>
            ))}
          </select>
        </div>

        {/* Genres */}
        <div>
          <label className="block text-sm font-medium text-gray-700 mb-3">
            Preferred Genres
          </label>
          <div className="space-y-2 max-h-48 overflow-y-auto">
            {genres.map((genre) => (
              <label key={genre} className="flex items-center">
                <input
                  type="checkbox"
                  checked={selectedGenres.includes(genre)}
                  onChange={() => handleGenreToggle(genre)}
                  className="h-4 w-4 text-primary-600 border-gray-300 rounded focus:ring-primary-500"
                />
                <span className="ml-3 text-sm text-gray-700">{genre}</span>
              </label>
            ))}
          </div>
          
          {selectedGenres.length > 0 && (
            <div className="mt-3">
              <div className="flex flex-wrap gap-1">
                {selectedGenres.map((genre) => (
                  <span
                    key={genre}
                    className="inline-flex items-center px-2 py-1 text-xs font-medium text-primary-700 bg-primary-100 rounded-full"
                  >
                    {genre}
                    <button
                      onClick={() => handleGenreToggle(genre)}
                      className="ml-1 text-primary-500 hover:text-primary-700"
                    >
                      <X className="h-3 w-3" />
                    </button>
                  </span>
                ))}
              </div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};