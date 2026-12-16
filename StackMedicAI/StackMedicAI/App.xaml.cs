namespace StackMedicAI
{
    public partial class App : global::Microsoft.Maui.Controls.Application
    {
        private readonly Services.ConnectivityService network;
        public App(Services.ConnectivityService network)
        {
            this.network = network;
            InitializeComponent();
        }

        protected override Window CreateWindow(
            IActivationState? activationState)
        {
            var window = new Window(new MainPage())
            {
                Title = "StackMedicAI"
            };
            window.Stopped += (_, _) => network.SetActive(false);
            window.Resumed += (_, _) => network.SetActive(true);
            window.Destroying += (_, _) => network.SetActive(false);
            return window;
        }
    }
}