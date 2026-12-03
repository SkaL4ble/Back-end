using API.Domains;
using API.DTOs.TicketDto;

namespace API.Features.GameficacaoFeature;

public static class CalcularNivelGameficacao
{
    public const int NivelMinimo = 1;
    public const int NivelMaximo = 10;

    public static int CalcularNivel(int experiencia)
    {
        if (experiencia >= 6000) return NivelMaximo;
        if (experiencia >= 4200) return 9;
        if (experiencia >= 3000) return 8;
        if (experiencia >= 2100) return 7;
        if (experiencia >= 1400) return 6;
        if (experiencia >= 900) return 5;
        if (experiencia >= 500) return 4;
        if (experiencia >= 250) return 3;
        if (experiencia >= 100) return 2;
        return NivelMinimo;
    }

    public static int CalcularExperienciaPorPrioridade(int prioridade) => prioridade switch
    {
        1 => 100,
        2 => 75,
        3 => 50,
        _ => throw new ArgumentOutOfRangeException(nameof(prioridade), "A prioridade deve estar entre 1 e 3.")
    };

    public static decimal LimitarNota(decimal valor) => Math.Clamp(valor, 0m, 100m);

    public static decimal CalcularPontuacaoTicket(
        ListarTicketDto ticket)
    {
        decimal pontuacao = 50;

        if (ticket.DataPrazo.HasValue &&
            ticket.DataEntrega.HasValue)
        {
            if (ticket.DataEntrega.Value <=
                ticket.DataPrazo.Value)
            {
                pontuacao += 30;
            }
            else
            {
                pontuacao -= 20;
            }
        }

        if (ticket.Prioridade == 1)
        {
            pontuacao += 20;
        }
        else if (ticket.Prioridade == 2)
        {
            pontuacao += 10;
        }

        return Math.Clamp(
            pontuacao,
            0,
            100);
    }
}
