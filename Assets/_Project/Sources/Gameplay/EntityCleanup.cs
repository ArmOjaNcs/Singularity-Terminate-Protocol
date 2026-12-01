using ECS.CommonComponents;
using Scellecs.Morpeh;

namespace Gameplay
{
    internal static class EntityCleanup
    {
        public static void Request(World world, Entity entity)
        {
            Entity request = world.CreateEntity();
            Stash<CleanupRequest> cleanupRequests = world.GetStash<CleanupRequest>();
            cleanupRequests.Set(request, new CleanupRequest { Candidate = entity });
        }
    }
}
