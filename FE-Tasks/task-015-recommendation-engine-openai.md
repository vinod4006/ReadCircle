
# Task 015: Recommendation Engine & OpenAI Integration

## Objective
Integrate the backend recommendations APIs into the frontend, supporting all algorithm types (top-rated, collaborative, content-based, LLM/AI-powered, mixed). Build UI components to display recommendations and allow users to generate fresh suggestions.

## Prerequisites
- Backend recommendation endpoints implemented and tested
- User authentication and token management in frontend
- Book and user profile features completed

## Tasks

### 15.1 Frontend API Service
- Implement `recommendationsService` to call:
	- `GET /api/v1/recommendations` (personalized, mixed)
	- `GET /api/v1/recommendations/top-rated` (public)
	- `GET /api/v1/recommendations/collaborative`
	- `GET /api/v1/recommendations/content-based`
	- `GET /api/v1/recommendations/llm`
	- `POST /api/v1/recommendations/generate` (refresh)
- Handle JWT authentication for protected endpoints
- Support all query parameters (count, genres, minRating, etc.)

### 15.2 React Hooks
- Create `useRecommendations` hook for fetching recommendations by type and filters
- Create `useGenerateRecommendations` hook for triggering fresh generation

### 15.3 UI Components
- `RecommendationsList`: displays recommended books with reason, score, and algorithm type
- `RecommendationCard`: shows book info, cover, and recommendation details
- Add recommendations section to dashboard/profile and fallback to top-rated for guests

### 15.4 Error Handling & Loading States
- Show loading spinners, error messages, and empty states
- Display recommendation reasons and algorithm info for transparency

### 15.5 Caching & Refresh
- Cache recommendations in frontend for session
- Call `/generate` after user adds new review or favorite

### 15.6 Acceptance Criteria
- [ ] All recommendation endpoints integrated and working
- [ ] UI displays recommendations with reasons and algorithm type
- [ ] Users can generate fresh recommendations
- [ ] Proper error handling and loading states
- [ ] Fallback to public recommendations for unauthenticated users

## Next Task
Task 016: Caching & Performance Optimization

## Estimated Time
4-5 hours
