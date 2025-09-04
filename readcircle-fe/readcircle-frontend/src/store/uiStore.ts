import { create } from 'zustand';

interface UIState {
  sidebarOpen: boolean;
  searchQuery: string;
  selectedGenres: string[];
  isLoading: boolean;
  
  // Actions
  setSidebarOpen: (open: boolean) => void;
  setSearchQuery: (query: string) => void;
  setSelectedGenres: (genres: string[]) => void;
  setLoading: (loading: boolean) => void;
  clearFilters: () => void;
}

export const uiStore = create<UIState>((set) => ({
  sidebarOpen: false,
  searchQuery: '',
  selectedGenres: [],
  isLoading: false,

  setSidebarOpen: (open) => set({ sidebarOpen: open }),
  setSearchQuery: (query) => set({ searchQuery: query }),
  setSelectedGenres: (genres) => set({ selectedGenres: genres }),
  setLoading: (loading) => set({ isLoading: loading }),
  clearFilters: () => set({ searchQuery: '', selectedGenres: [] }),
}));