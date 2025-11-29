using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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
            
            // Set thumbnail if available (similar to PostViewCell logic)
            if (!string.IsNullOrEmpty(post.Thumbnail) && post.Thumbnail != "" && 
                post.Thumbnail != "default" && post.Thumbnail != "nsfw")
            {
                PostThumbnail.IsVisible = true;
                
                try
                {
                    PostThumbnail.Source = ImageSource.FromUri(new Uri(post.Thumbnail));
                    
                    // Add tap gesture to open the post URL
                    string url = post.Url?.Replace("&", "&") ?? 
                                post.Preview?.Images?.FirstOrDefault()?.Source?.Url?.Replace("&", "&") ?? 
                                post.Url;
                    
                    if (!string.IsNullOrEmpty(url))
                    {
                        var gesture = new TapGestureRecognizer();
                        gesture.Tapped += (sender, eventArgs) => Device.OpenUri(new Uri(url));
                        PostThumbnail.GestureRecognizers.Add(gesture);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[ex] Error setting post thumbnail: {ex.Message}");
                    PostThumbnail.IsVisible = false;
                }
            }
            
            // Try to find and display images from the post
            DisplayPostImages(post);
        }
        
        private void DisplayPostImages(PostsCommentModel post)
        {
            // Clear any existing images
            PostImages.Children.Clear();
            
            bool hasImages = false;
            
            // First try to use preview images (higher quality)
            if (post.Preview?.Images != null && post.Preview.Images.Count > 0)
            {
                foreach (var previewImage in post.Preview.Images)
                {
                    if (previewImage.Source?.Url != null)
                    {
                        try
                        {
                            var image = new Image
                            {
                                Source = ImageSource.FromUri(new Uri(previewImage.Source.Url.Replace("&", "&"))),
                                Aspect = Aspect.AspectFit,
                                HorizontalOptions = LayoutOptions.FillAndExpand,
                                HeightRequest = 300
                            };
                            
                            PostImages.Children.Add(image);
                            hasImages = true;
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[ex] Error loading preview image: {ex.Message}");
                        }
                    }
                }
            }
            
            // If no preview images, try thumbnail
            if (!hasImages && !string.IsNullOrEmpty(post.Thumbnail) && 
                post.Thumbnail != "" && post.Thumbnail != "default" && post.Thumbnail != "nsfw")
            {
                try
                {
                    var image = new Image
                    {
                        Source = ImageSource.FromUri(new Uri(post.Thumbnail)),
                        Aspect = Aspect.AspectFit,
                        HorizontalOptions = LayoutOptions.FillAndExpand,
                        HeightRequest = 300
                    };
                    
                    PostImages.Children.Add(image);
                    hasImages = true;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[ex] Error loading thumbnail: {ex.Message}");
                }
            }
            
            // If still no images, try direct URL checking (fallback)
            if (!hasImages && !string.IsNullOrEmpty(post.Url))
            {
                string postUrl = post.Url;
                if (IsImageUrl(postUrl) || postUrl.Contains("i.redd.it"))
                {
                    try
                    {
                        var image = new Image
                        {
                            Source = ImageSource.FromUri(new Uri(postUrl)),
                            Aspect = Aspect.AspectFit,
                            HorizontalOptions = LayoutOptions.FillAndExpand,
                            HeightRequest = 300
                        };
                        
                        PostImages.Children.Add(image);
                        hasImages = true;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[ex] Error loading URL image: {ex.Message}");
                    }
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