namespace WPFUI.Services
{
    public class ViewModelFactory
    {
        private readonly IServiceProvider _serviceProvider;

        public ViewModelFactory(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public TViewModel Create<TViewModel>() where TViewModel : class
        {
            var viewModel = _serviceProvider.GetService(typeof(TViewModel)) as TViewModel;
            if (viewModel == null)
            {
                throw new InvalidOperationException($"Could not create ViewModel of type {typeof(TViewModel).Name}");
            }
            return viewModel;
        }
    }
}
