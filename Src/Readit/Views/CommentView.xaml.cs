using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Readit.Contracts;
using Readit.Models;
using Readit.Navigators;
using Readit.Presenters;
using Xamarin.Forms;

namespace Readit.Views
{
    public partial class CommentView : CommentContract.IView
    {
        private readonly CommentContract.INavigator _navigator;
        private readonly CommentContract.IPresenter _presenter;
        private PostsCommentModel _post; // holds t3 post for header

        public CommentView(string commentPermalink)
        {
            _presenter = new CommentPresenter(this);
            _navigator = new CommentNavigator(this);

            //RnD
            SubscribeToMessages();

            InitializeComponent();

            SearchItem.Clicked += (sender, args) => _navigator.ShowSearchScreen();

            Comments = new ObservableCollection<PostsCommentModel>();
            
            CommentListView.ItemsSource = Comments;
            _presenter.UpdateComments(commentPermalink);

            //RequestUpdate();
        }

        private ObservableCollection<PostsCommentModel> Comments { get; }


        //ObservableCollection<List<PostsCommentModel>>();

        // AddComments
        public void AddComments(List<PostsModel> models)
        {
            // Reddit returns an array: [0] = post (t3), [1] = comments (t1)
            if (models == null || models.Count == 0) return;

            // Extract post (t3) as header if available
            var first = models[0];
            if (first?.Data?.Children != null)
            {
                foreach (var child in first.Data.Children)
                {
                    if (child.Kind == "t3")
                    {
                        _post = child.Data;
                        SetHeader(_post);
                        break;
                    }
                }
            }

            // Extract comments (t1) from the rest of arrays
            int commentCount = 0;
            //const int maxComments = 10; // Ограничиваем количество комментариев до 10
            
            for (int i = 1; i < models.Count; i++)
            {
                var model = models[i];
                if (model?.Data?.Children == null) continue;

                foreach (var child in model.Data.Children)
                {
                    if (child.Kind == "t1")// && commentCount < maxComments)
                    {
                        Comments.Add(child.Data);
                        commentCount++;
                    }
                }
                
                //if (commentCount >= maxComments) break; // Прекращаем, если достигли лимита
            }
        }//AddComments

        private void SubscribeToMessages()
        {
            MessagingCenter.Subscribe<CommentViewCell, string>
            (
                this, "CommentClicked", (sender, arg) =>
                {
                    if (arg != null)
                    {
                        // Delete last char of string 
                        arg = arg.TrimEnd('/');

                        _navigator.ShowCommentScreen(arg);
                    }
                });

            MessagingCenter.Subscribe<SearchView, string>(this,
                "UpdateComment", (sender, arg) =>
                {
                    if (arg != null)
                    {
                        RequestUpdate(arg, true);
                    }
                });
        }

        //RnD
        private void RequestUpdate(string comment = "comment", bool clearList = false)
        {
            SetTitle(comment);

            if (clearList)
            {
                Comments.Clear();
            }

            _presenter.UpdateComments(comment);
        }


        private void SetTitle(string title)
        {
            if (title == "")
            {
                title = "Comments Page";
            }
            Title = title;
        }

        private void SetHeader(PostsCommentModel post)
        {
            if (post == null) return;

            PostTitle.Text = post.Title;
            PostAuthor.Text = $"by {post.Author}";
            PostBody.Text = string.IsNullOrWhiteSpace(post.Selftext) ? "No text content" : post.Selftext;
            
            // Try to find and display images from the post
            DisplayPostImages(post);
        }
        
        private void DisplayPostImages(PostsCommentModel post)
        {
            // Clear any existing images
            PostImages.Children.Clear();
            
            // First, try to get images from the post's preview data (if available)
            // Since PostsCommentModel doesn't have preview field directly,
            // we'll try to extract image URLs from the post's URL or body
            
            bool hasImages = false;
            
            // Check if the post URL itself is an image
            if (!string.IsNullOrEmpty(post.Url))
            {
                string postUrl = post.Url;
                if (IsImageUrl(postUrl))
                {
                    var image = new Image
                    {
                        Source = ImageSource.FromUri(new Uri(postUrl)),
                        Aspect = Aspect.AspectFit,
                        HorizontalOptions = LayoutOptions.FillAndExpand,
                        HeightRequest = 300 // Limit height for mobile display
                    };
                    
                    PostImages.Children.Add(image);
                    hasImages = true;
                }
                // Special handling for Reddit image posts (i.redd.it)
                else if (postUrl.Contains("i.redd.it"))
                {
                    var image = new Image
                    {
                        Source = ImageSource.FromUri(new Uri(postUrl)),
                        Aspect = Aspect.AspectFit,
                        HorizontalOptions = LayoutOptions.FillAndExpand,
                        HeightRequest = 300 // Limit height for mobile display
                    };
                    
                    PostImages.Children.Add(image);
                    hasImages = true;
                }
            }
            
            // Update visibility based on whether we have images
            PostImages.IsVisible = hasImages;
        }
        
        private bool IsImageUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            
            url = url.ToLower();
            return url.EndsWith(".jpg") || url.EndsWith(".jpeg") ||
                   url.EndsWith(".png") || url.EndsWith(".gif") ||
                   url.EndsWith(".bmp") || url.EndsWith(".webp");
        }
    }
}