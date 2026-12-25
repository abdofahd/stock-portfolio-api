using StockPortfolio.Api.DTOs.Comment;
using StockPortfolio.Api.Models;

namespace StockPortfolio.Api.Interfaces
{
    public interface ICommentRepository
    {
        public Task<List<Comment>> GetAllCommentsAsync();
        public Task<Comment?> GetCommentByIdAsync(int id);

        public Task<Comment> CreateCommentAsync(CreateCommentRequestDto commentDto, int stockId);
        public Task<Comment> UpdateCommentAsync(Comment commentModel, int id);

        public Task<Comment> DeleteCommentAsync(int id);
    }
}
