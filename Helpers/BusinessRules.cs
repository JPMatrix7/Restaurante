namespace Restaurante.Helpers;

public static class BusinessRules
{
    public const decimal DescontoPratoDoDia = 0.20m;

    public const int DuracaoReservaHoras = 2;

    public const int AntecedenciaMinimaDefaultMinutos = 120;

    public const int HorarioInicioReservaDefaultMinutos = 18 * 60;

    public const int HorarioFimReservaDefaultMinutos = 22 * 60;

    public const int MinutoMinimoReservaJantar = 17 * 60;

    public const int MinutoMaximoReservaJantar = 24 * 60;
}
