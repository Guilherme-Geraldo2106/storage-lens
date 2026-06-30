using CommunityToolkit.Mvvm.ComponentModel;
using StorageLens.Core.Services;

namespace StorageLens.App.ViewModels;

public sealed partial class DeletionConfirmationViewModel : ObservableObject
{
    public DeletionConfirmationViewModel(
        IReadOnlyList<string> paths,
        long estimatedBytes,
        bool isPermanent)
    {
        Paths = paths;
        EstimatedBytes = estimatedBytes;
        IsPermanent = isPermanent;
        ItemCount = paths.Count;
    }

    public IReadOnlyList<string> Paths { get; }
    public int ItemCount { get; }
    public long EstimatedBytes { get; }
    public bool IsPermanent { get; }

    public string EstimatedSizeText => ByteFormatter.Format(EstimatedBytes);

    public string Title => IsPermanent
        ? "Confirmar exclusão permanente"
        : "Confirmar envio para a Lixeira";

    public string Message => IsPermanent
        ? "Esta ação não pode ser desfeita. Os itens serão removidos permanentemente do disco."
        : "Os itens selecionados serão movidos para a Lixeira do Windows.";

    [ObservableProperty]
    private string _permanentConfirmationText = string.Empty;

    public bool CanConfirmPermanent =>
        !IsPermanent || string.Equals(PermanentConfirmationText, "EXCLUIR", StringComparison.Ordinal);

    partial void OnPermanentConfirmationTextChanged(string value) =>
        OnPropertyChanged(nameof(CanConfirmPermanent));
}
