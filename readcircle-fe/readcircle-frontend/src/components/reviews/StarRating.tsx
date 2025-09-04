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