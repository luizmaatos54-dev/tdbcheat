namespace TDBCheat.Views;

/// <summary>Telas de treino que respondem aos atalhos F5 (iniciar) e Esc (parar).</summary>
public interface ILabView
{
    void StartOrRestart();
    void Stop();
}
