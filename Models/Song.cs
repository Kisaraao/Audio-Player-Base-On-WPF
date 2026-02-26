using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WPF音乐播放器.Models
{
    public partial class Song : ObservableObject
    {
        [ObservableProperty]
        private string _title;

        [ObservableProperty]
        private string _path;

        [ObservableProperty]
        private TimeSpan _duration;
    }
}
