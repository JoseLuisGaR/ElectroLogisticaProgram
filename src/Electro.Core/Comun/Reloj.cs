// Ruta: src/Electro.Core/Comun/Reloj.cs · Responsable: A
using System;

namespace Electro.Core.Comun;

/// <summary>Fuente de fecha y hora inyectable, para que las pruebas sean deterministas.</summary>
public interface IReloj
{
    DateTime Ahora { get; }
}

/// <summary>Reloj real. Trunca a segundos porque SQLite guarda fechas como 'yyyy-MM-ddTHH:mm:ss'.</summary>
public sealed class RelojSistema : IReloj
{
    public DateTime Ahora
    {
        get
        {
            DateTime ahora = DateTime.Now;
            return new DateTime(ahora.Year, ahora.Month, ahora.Day, ahora.Hour, ahora.Minute, ahora.Second, DateTimeKind.Unspecified);
        }
    }
}

/// <summary>Reloj controlado manualmente para pruebas.</summary>
public sealed class RelojFijo : IReloj
{
    private DateTime _fecha;

    public RelojFijo(DateTime fecha)
    {
        _fecha = fecha;
    }

    public DateTime Ahora => _fecha;

    public void Avanzar(TimeSpan lapso)
    {
        _fecha = _fecha.Add(lapso);
    }
}
