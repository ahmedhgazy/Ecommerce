using EcommerceApi.Application.DTOs.Common;
using EcommerceApi.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace EcommerceApi.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PromotionsController(IPromotionService promotionService) : ControllerBase
    {
        private readonly IPromotionService _promotionService = promotionService;

        [HttpGet("flash-sale")]
        public async Task<ActionResult<ApiResponse<DateTime>>> GetFlashSaleEndDate()
        {
            var endDate = await _promotionService.GetFlashSaleEndDateAsync();
            return Ok(ApiResponse<DateTime>.SuccessResponse(endDate));
        }
    }
}
