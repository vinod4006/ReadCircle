import { useQuery, useInfiniteQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { booksService } from '../services/books';
import { BookSearchRequest, Book, BookDetail } from '../types/book';
import { PaginatedResponse } from '../types/api';
import { toast } from 'react-hot-toast';

export const useBooks = (searchRequest: BookSearchRequest) => {
  return useQuery({
    queryKey: ['books', searchRequest],
    queryFn: () => booksService.getBooks(searchRequest),
    placeholderData: (previousData) => previousData,
    staleTime: 5 * 60 * 1000, // 5 minutes
  });
};

export const useInfiniteBooks = (searchRequest: Omit<BookSearchRequest, 'page'>) => {
  return useInfiniteQuery({
    queryKey: ['books-infinite', searchRequest],
    queryFn: ({ pageParam }: { pageParam: number }) =>
      booksService.getBooks({ ...searchRequest, page: pageParam }),
    initialPageParam: 1,
    getNextPageParam: (lastPage: PaginatedResponse<Book>) => {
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