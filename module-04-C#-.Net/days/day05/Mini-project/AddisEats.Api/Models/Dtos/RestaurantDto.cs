using AddisEats.Api.Models;
namespace AddisEats.Api.Models.Dtos;

public record RestaurantDto(int Id, string Name, string Area, decimal DeliveryFeeEtb);
