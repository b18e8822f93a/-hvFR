# OpenAI Vector Search Page Update

## Summary
Updated the Vector Search page at `/Portal/Search` to use OpenAI's vector search API directly instead of going through the backend API.

## Changes Made

### UI Enhancements
1. **Geography Filtering**: Added an optional input field to filter results by geography (e.g., England, Scotland)
2. **Configurable Results**: Added a `Results to retrieve` input field to control `topK` between 1-50 (defaults to 5)
3. **Improved Description**: Updated the page description to clarify it uses OpenAI vector search

### Frontend (JavaScript) Updates
- **API Endpoint**: Changed from `/Portal/Search/Query` (backend API) to `/Portal/Search/VectorStoreQuery` (direct OpenAI)
- **Request Format**: Now sends `topK` and optional `geography` parameters to the OpenAI endpoint
- **Response Handling**: Updated to handle OpenAI's raw response format with `results` array
- **Result Rendering**: Simplified display to show search results with scores (formatted as percentages)
- **Validation**: Added validation for `topK` values (1-50) and improved error handling

### Backend Considerations
The existing `VectorStoreQuery` endpoint in `SearchController` already supports:
- Direct OpenAI vector store API calls
- Geography-based filtering via OpenAI's filter syntax
- Proper error handling and logging

No backend changes were needed as the endpoint was already properly configured.

## Configuration Required
Ensure these environment variables are set:
- `OpenAi:ApiKey` or `OPENAI_API_KEY` - Your OpenAI API key
- `OpenAi:VectorStoreId` or `VECTOR_STORE_ID` - Your OpenAI vector store ID

## Testing
1. Build succeeded without errors
2. The page will call `/Portal/Search/VectorStoreQuery` with the user's query and optional filters
3. Results are rendered as a list of retrieved sources with similarity scores

## Page Features
- ✅ Direct OpenAI vector search integration
- ✅ Optional geography filtering
- ✅ Configurable result count (1-50)
- ✅ Responsive error handling
- ✅ Real-time status messages during search
