namespace MyHotix.Helpdesk.Domain.Entities;

public class HotelReclamation
{
    public decimal HotelReclamationId { get; set; }
    public decimal? HotelId { get; set; }
    public short TypeReclamationId { get; set; } = 1; // Default type
    public short OrigineReclamationId { get; set; } = 1; // Default origin  
    public short EtatReclamationId { get; set; } = 1; // Default state
    public DateTime? HotelReclamationDate { get; set; }
    public string? HotelReclamationDetails { get; set; }
    public string? HotelReclamationComment { get; set; }
    public string? FamilleRecalamation { get; set; }
    public decimal? GrhEmpId { get; set; }
    public DateTime? HotelReclamationHeure { get; set; }
    public DateTime? HotelRecResolveDate { get; set; }
    public DateTime? HotelRecResolveHeure { get; set; }
    public DateTime? HotelRecResolveSysHeure { get; set; }
    public DateTime? HotelRecResolveSysDate { get; set; }
    public decimal? ApplicationId { get; set; }
    public DateTime? HotelReclamationDateCreat { get; set; }
    public DateTime? HotelReclamationHeureCreat { get; set; }
    public string? HotelReclamationFrom { get; set; }
    public int? HotelReclamationNumSeqYear { get; set; }
    public int? HotelReclamationNumSeq { get; set; }
    public string? EmailSourceId { get; set; }
}
