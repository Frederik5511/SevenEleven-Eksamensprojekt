using System.Windows;
using SevenEleven.Core.Repositories;
using SevenEleven.WPF.ViewModels;
using SevenEleven.WPF.Views;
using SevenEleven.Core.Services;

namespace SevenEleven.WPF
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            string connectionString =
                "Server=localhost;" +
                "Database=SevenElevenDB;" +
                "Trusted_Connection=True;" +
                "TrustServerCertificate=True;";

            InventoryRepository repository =
                new InventoryRepository(connectionString);

            InventoryViewModel viewModel =
                new InventoryViewModel(repository);

            InventoryView.DataContext = viewModel;

            SaleRepository saleRepository = new SaleRepository(connectionString);
            SaleViewModel saleViewModel = new SaleViewModel(saleRepository, repository);

            SaleView.DataContext = saleViewModel;
            OrderView.DataContext = new OrderViewModel(repository, new OrderRepository(connectionString));
            ReceivingView.DataContext = new ReceivingViewModel(repository);
            SeasonView.DataContext = new SeasonViewModel(new SeasonRepository(connectionString));
            StockSalesView.DataContext = new StockSalesViewModel(new ReportRepository(connectionString));

            ProductRepository productRepository = new ProductRepository(connectionString);
            ProductService productService = new ProductService(productRepository);
            ProductOverviewViewModel formViewModel = new ProductOverviewViewModel(productService);

            formViewModel.Categories.AddRange(productRepository.GetCategories());
            ProductForm.DataContext = formViewModel;

            viewModel.LoadInventory(1);
        }
    }
}
