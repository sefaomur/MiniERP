namespace MiniERP.Domain.Common;

// Bu arayüzü kime verirsek, o sınıfta TenantId olmak zorunda kalacak.
public interface IMustHaveTenant
{
    string TenantId { get; set; } 
}