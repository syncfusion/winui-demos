namespace Syncfusion.KanbanDemos.WinUI
{
    using System;
    using System.Collections.ObjectModel;
    using System.ComponentModel;
    using Microsoft.UI.Xaml.Controls;
    using Microsoft.UI.Xaml.Media.Imaging;
    using Syncfusion.UI.Xaml.Kanban;

    /// <summary>
    /// Represents a ViewModel that manages the task details for the virtualization sample.
    /// </summary>
    public class VirtualizationViewModel : INotifyPropertyChanged, IDisposable
    {
        #region Fields

        /// <summary>
        /// Stores the collection of <see cref="KanbanModel"/> objects.
        /// </summary>
        private ObservableCollection<KanbanModel> taskDetails;

        /// <summary>
        /// Specifies the number of cards generated for the sample.
        /// </summary>
        private const int CardCount = 1000;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the collection of <see cref="KanbanModel"/> objects representing tasks in various stages.
        /// </summary>
        public ObservableCollection<KanbanModel> TaskDetails
        {
            get
            {
                return this.taskDetails;
            }
            set
            {
                this.taskDetails = value;
                this.OnPropertyChanged(nameof(TaskDetails));
            }
        }

        #endregion

        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="VirtualizationViewModel"/> class.
        /// </summary>
        public VirtualizationViewModel()
        {
            this.TaskDetails = this.GetTaskDetails();
        }

        #endregion

        #region Events

        /// <summary>
        /// Occurs when a property value changes.
        /// </summary>
        public event PropertyChangedEventHandler PropertyChanged;

        #endregion

        #region Methods

        /// <summary>
        /// Releases the resources used by the view model.
        /// </summary>
        public void Dispose()
        {
            this.TaskDetails?.Clear();
            this.TaskDetails = null;
        }

        /// <summary>
        /// Raises the <see cref="PropertyChanged"/> event.
        /// </summary>
        /// <param name="propertyName">The name of the changed property.</param>
        protected void OnPropertyChanged(string propertyName)
        {
            this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// Method to get the kanban model collections.
        /// </summary>
        /// <returns>The kanban model collections.</returns>
        private ObservableCollection<KanbanModel> GetTaskDetails()
        {
            var tasks = new ObservableCollection<KanbanModel>();

            string path = @"ms-appx:///";
#if Main_SB
            path = @"ms-appx:///kanban/";
#endif
            string[] images = { "People_Circle14.png", "People_Circle23.png", "People_Circle13.png", "People_Circle31.png" };
            string[] categories = { "Open", "In Progress", "Review", "Closed" };
            string[] priorities = { "Low", "Normal", "High" };
            string[] titles =
            {
                "Application performance",
                "Edge browser issues",
                "Filtering feature",
                "Add input validation",
                "Customer meeting",
                "SQL Server analysis",
                "Chrome compatibility",
                "Data binding issues",
                "Search optimization",
                "UI responsiveness",
                "Database migration",
                "API documentation",
                "Security audit",
                "Performance profiling",
                "Mobile optimization",
                "Accessibility support",
                "Code refactoring",
                "Testing automation",
                "Deployment pipeline",
                "Monitoring setup",
                "User feedback integration",
                "Cache optimization",
                "Memory leaks fix",
                "Load balancing"
            };
            string[] descriptions =
            {
                "Improve overall application performance and response times.",
                "Fix rendering issues reported in Edge browser.",
                "Enhance filtering feature with advanced options.",
                "Add comprehensive input validation for all fields.",
                "Arrange web meeting with client for requirements.",
                "Analyze SQL Server connection and optimize queries.",
                "Ensure compatibility with latest Chrome version.",
                "Fix data binding issues in complex scenarios.",
                "Optimize search functionality for faster results.",
                "Improve UI responsiveness and animations.",
                "Plan and execute database migration strategy.",
                "Complete API documentation with examples.",
                "Conduct security audit and fix vulnerabilities.",
                "Profile application performance bottlenecks.",
                "Optimize mobile app for various screen sizes.",
                "Implement WCAG accessibility standards.",
                "Refactor legacy code for maintainability.",
                "Automate regression testing suite.",
                "Setup CI/CD deployment pipeline.",
                "Configure monitoring and alerting.",
                "Integrate user feedback into product roadmap.",
                "Optimize caching strategy for better performance.",
                "Identify and fix memory leak issues.",
                "Implement load balancing for scalability."
            };

            for (int i = 0; i < CardCount; i++)
            {
                int templateIndex = i % titles.Length;
                tasks.Add(new KanbanModel
                {
                    Id = (1001 + i).ToString(),
                    Title = titles[templateIndex] + " #" + (i + 1),
                    Description = descriptions[templateIndex],
                    Category = categories[(i / titles.Length + i) % categories.Length],
                    IndicatorColorKey = priorities[(i * 7 / 3) % priorities.Length],
                    Tags = new System.Collections.Generic.List<string> { GetTagForIndex(i) },
                    Image = new Image
                    {
                        Source = new BitmapImage(new Uri(path + "Assets/Kanban/" + images[i % images.Length]))
                    }
                });
            }

            return tasks;
        }

        /// <summary>
        /// Gets the appropriate tag for a given index.
        /// </summary>
        /// <param name="index">The index of the task.</param>
        /// <returns>A tag string for the task.</returns>
        private string GetTagForIndex(int index)
        {
            string[] tagsList = { "Performance", "Bug", "Feature", "Enhancement", "Meeting", "Database", "UI", "Security", "Documentation", "DevOps", "Testing", "Mobile", "Accessibility", "Technical Debt", "Infrastructure", "Customer", "Backend", "Frontend" };
            return tagsList[index % tagsList.Length];
        }

        #endregion
    }
}
