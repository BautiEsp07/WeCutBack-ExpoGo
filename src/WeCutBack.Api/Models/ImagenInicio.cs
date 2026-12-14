namespace WeCutBack.Api.Models;

public class ImagenInicio
{
    public int Id { get; set; }
    public string ImagenUrl { get; set; } = "";
    public string TextoAlternativo { get; set; } = "";
    public int Orden { get; set; }
    public bool Activo { get; set; } = true;
}

