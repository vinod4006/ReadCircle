import { Book, BookDetail, BookSearchRequest } from '../types/book';
import { ApiResponse, PaginatedResponse } from '../types/api';
import api from './api';

export const booksService = {
  async getBooks(searchRequest: BookSearchRequest): Promise<PaginatedResponse<Book>> {
    const params = new URLSearchParams();
    
    Object.entries(searchRequest).forEach(([key, value]) => {
      if (value !== undefined && value !== null) {
        if (Array.isArray(value)) {
          value.forEach(item => params.append(key, item.toString()));
        } else {
          params.append(key, value.toString());
        }
      }
    });

    const response = await api.get<PaginatedResponse<Book>>(`/books?${params.toString()}`);
    return response.data;
  },

  async getBookById(bookId: string): Promise<BookDetail> {
    const response = await api.get<ApiResponse<BookDetail>>(`/books/${bookId}`);
    return response.data.data!;
  },

  async getGenres(): Promise<string[]> {
    const response = await api.get<ApiResponse<string[]>>('/books/genres');
    return response.data.data!;
  },
};