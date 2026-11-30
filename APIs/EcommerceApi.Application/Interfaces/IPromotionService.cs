using System;
using System.Threading.Tasks;

namespace EcommerceApi.Application.Interfaces
{
    public interface IPromotionService
    {
        Task<DateTime> GetFlashSaleEndDateAsync();
    }
}
