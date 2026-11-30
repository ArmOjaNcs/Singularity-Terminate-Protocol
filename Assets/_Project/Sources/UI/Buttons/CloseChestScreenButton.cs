using Core.Services;
using Zenject;

namespace UI
{
    public class CloseChestScreenButton : UIButton
    {
        [Inject] private UIService _uiService;

        public override void HandleClick()
        {
            _uiService.HideChestScreen();
        }
    }
}