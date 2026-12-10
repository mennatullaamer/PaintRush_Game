using UnityEngine;

namespace PaintRush
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameManager))]
    public sealed class VictoryPresentation : MonoBehaviour
    {
        [SerializeField] private FactoryDistrictRestoration restoration;
        private PaintRushMenus menus;
        private GameManager game;

        private void Awake() => game = GetComponent<GameManager>();

        private void OnEnable() => game.PresentationChanged += Render;

        private void OnDisable()
        {
            game.PresentationChanged -= Render;
            if (menus != null)
            {
                menus.gameObject.SetActive(false);
                Destroy(menus.gameObject);
                menus = null;
            }
        }

        public bool TryBack() => menus != null && menus.TryBack();

        private void Render()
        {
            if (game.state == GameState.Playing && !game.IsPaused)
            {
                if (menus != null) menus.Hide();
                return;
            }

            if (menus == null) menus = PaintRushMenus.Create(transform);
            if (game.IsPaused)
                menus.ShowPause(game);
            else
                menus.ShowResult(game, restoration);
        }
    }
}
