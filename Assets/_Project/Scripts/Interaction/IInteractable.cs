namespace Rush.Interaction
{
    /// <summary>
    /// Something the player can aim at and press interact on. Put the implementing component on the object's
    /// collider or any parent of it, so <see cref="PlayerInteractor"/> can find it with a raycast.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Action shown in the prompt, e.g. "Talk" for "Press E to Talk".</summary>
        string InteractionVerb { get; }

        bool CanInteract(PlayerInteractor interactor);

        /// <summary>
        /// Starts the interaction. Return true if it stays open (like a conversation): movement and look are paused,
        /// the cursor is freed for UI, and the next interact press closes it instead of starting something new.
        /// Call <see cref="PlayerInteractor.EndInteraction"/> to close it from inside.
        /// </summary>
        bool BeginInteraction(PlayerInteractor interactor);

        /// <summary>Called when an open interaction closes, however it was closed.</summary>
        void EndInteraction(PlayerInteractor interactor);
    }
}
