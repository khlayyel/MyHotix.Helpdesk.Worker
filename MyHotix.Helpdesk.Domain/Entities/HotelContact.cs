namespace MyHotix.Helpdesk.Domain.Entities;

public class HotelContact
{
    public decimal HotelContactId { get; set; }
    public decimal HotelId { get; set; }
    public string? HotelContactNom { get; set; }
    public string? HotelContactPrenom { get; set; }
    public string? HotelContactFonction { get; set; }
    public string? HotelContactTel { get; set; }
    public string? HotelContactEmail { get; set; }
    public string? HotelContactComment { get; set; }
}
