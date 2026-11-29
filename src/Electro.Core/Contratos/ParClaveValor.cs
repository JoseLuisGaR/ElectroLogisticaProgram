// Ruta: src/Electro.Core/Contratos/ParClaveValor.cs · Responsable: A
namespace Electro.Core.Contratos;

/// <summary>Par inmutable clave/valor usado por el ABB y por la carga ordenada desde SQLite.</summary>
public readonly struct ParClaveValor<TClave, TValor>
{
    public ParClaveValor(TClave clave, TValor valor)
    {
        Clave = clave;
        Valor = valor;
    }

    public TClave Clave { get; }

    public TValor Valor { get; }

    public override string ToString() => $"{Clave} → {Valor}";
}
