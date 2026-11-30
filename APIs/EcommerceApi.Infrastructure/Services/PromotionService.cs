using EcommerceApi.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace EcommerceApi.Infrastructure.Services
{
    public class PromotionService(IConfiguration configuration) : IPromotionService
    {
        public Task<DateTime> GetFlashSaleEndDateAsync()
        {
            // 1. Check for manual override in configuration
            var endDateStr = configuration["FlashSale:EndDate"];
            if (!string.IsNullOrEmpty(endDateStr) && DateTime.TryParse(endDateStr, out var endDate))
            {
                return Task.FromResult(endDate.ToUniversalTime());
            }
            var nextBlackFriday = CalculateNextBlackFriday();
            return Task.FromResult(nextBlackFriday);
        }

        private DateTime CalculateNextBlackFriday()
        {
            var now = DateTime.UtcNow;
            var year = now.Year;
            var blackFriday = GetBlackFridayDate(year);
            if (now > blackFriday)
            {
                blackFriday = GetBlackFridayDate(year + 1);
            }

            return blackFriday;
        }

        private DateTime GetBlackFridayDate(int year)
        {
            var novemberFirst = new DateTime(year, 11, 1, 0, 0, 0, DateTimeKind.Utc);
            int daysUntilThursday = ((int)DayOfWeek.Thursday - (int)novemberFirst.DayOfWeek + 7) % 7;
            var firstThursday = novemberFirst.AddDays(daysUntilThursday);
            var thanksgiving = firstThursday.AddDays(21);
            return thanksgiving.AddDays(1);
        }
    }
}
