namespace HH
{
    public interface IInteractable
    {
        /// <summary>Text shown under the crosshair. Return null to show nothing.</summary>
        string GetPrompt(Interactor interactor);
        void Interact(Interactor interactor);
    }
}
