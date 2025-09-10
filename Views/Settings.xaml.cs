using ResearchApp.Models;
using System;
using ResearchApp.Services;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using ResearchApp.ViewModels;


namespace ResearchApp.Views;

public partial class Settings : ContentPage
{
	private readonly SettingsViewModel _viewModel;
    public Settings( SettingsViewModel viewModel)
	{
		InitializeComponent();
		_viewModel = viewModel;
		BindingContext = _viewModel;
    }
}