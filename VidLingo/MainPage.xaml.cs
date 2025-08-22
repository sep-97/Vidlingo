using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;

namespace VidLingo;

public partial class MainPage : ContentPage
{
    public static readonly BindableProperty VideoUrlProperty =
        BindableProperty.Create(
            nameof(VideoUrl),
            typeof(string),
            typeof(MainPage),
            default(string));

    public string VideoUrl
    {
        get => (string)GetValue(VideoUrlProperty);
        set => SetValue(VideoUrlProperty, value);
    }

    private bool _isPlaying = false;

    public MainPage()
    {
        //InitializeComponent();
        BindingContext = this;
    }

}
