using Scellecs.Morpeh;

namespace ECS.CommonComponents
{
    [System.Serializable]
    public struct PauseEvent : IComponent
    {
        public bool IsActive;
    }
}