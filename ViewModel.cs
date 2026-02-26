using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.WindowsAPICodePack.Dialogs;
using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.Metrics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using WPF音乐播放器.Models;
using System.Xml.Serialization;
using System.IO;
using System.Diagnostics;

namespace WPF音乐播放器
{
    public partial class ViewModel : ObservableObject
    {

        private ObservableCollection<Song> _songs = new();
        public ObservableCollection<Song> Songs => _songs;

        public ViewModel()
        {
            LoadFolder();
        }

        [ObservableProperty]
        private string _currentFolder;

        [ObservableProperty]
        private bool _isPlaying;

        [ObservableProperty]
        private Song _currentSong;

        [ObservableProperty]
        private Song _selectedSong;

        [ObservableProperty]
        private TimeSpan _currentDuration;

        [ObservableProperty]
        private Save _save;

        private string _savePath = "save.xml";

        private XmlSerializer serializer = new(typeof(Save));

        private void LoadFolder()
        {
            if (File.Exists(_savePath)) 
            {
                using (StreamReader sw = new(_savePath)) 
                {
                    Save = (Save)serializer.Deserialize(sw);
                    CurrentFolder = Save._path;
                    LoadSong();
                }
            }
            else
            {
                Save = new();
                System.Windows.MessageBox.Show("未检测到存档文件，将不会自动读取上一次打开的文件夹。", "Audio Manager - 警告");
            }
        }

        private void WriteSave()
        {
            using (StreamWriter sw = new(_savePath))
            {
                serializer.Serialize(sw, Save);
            }
        }

        [RelayCommand]
        public void SelectFolder()
        {
            var dialog = new CommonOpenFileDialog();
            dialog.IsFolderPicker = true;
            dialog.Title = "选择存放音乐文件的文件夹";
            if (dialog.ShowDialog() == CommonFileDialogResult.Ok) 
            {
                CurrentFolder = dialog.FileName;
                Save._path = dialog.FileName;
                LoadSong();
            }
        }
        private async void LoadSong()
        {
            Songs.Clear();
            var files = await Task.Run(() => 
                Directory.EnumerateFiles(CurrentFolder, "*.mp3", SearchOption.AllDirectories).ToList());
            WriteSave();
            foreach (var file in files) 
            { 
                var song = await Task.Run(() => ReadFromFile(file));
                Songs.Add(song);
            }
        }

        private Song ReadFromFile(string file)
        {
            using var tagFile = TagLib.File.Create(file);
            return new Song
            {
                Title = System.IO.Path.GetFileNameWithoutExtension(file),
                Duration = GetDuration(file),
                Path = file
            };
        }

        private TimeSpan GetDuration(string filepath)
        {
            using (var reader = new Mp3FileReader(filepath)) 
            {
                return reader.TotalTime;
            }
        }

        [ObservableProperty]
        private float _volume = 0.3f;

        private AudioFileReader? _reader;
        private WaveOutEvent? _waveOut;

        partial void OnVolumeChanged(float value)
        {
            if (_reader != null) { _reader.Volume = Volume; Save._volume = Volume; WriteSave(); }
        }

        [RelayCommand]
        public void StopSong()
        {
            if (_reader != null) 
            {
                _reader.Dispose();
            }
            _reader = null;

            if (_waveOut != null)
            {
                _waveOut.PlaybackStopped -= _waveOut_PlaybackStopped;  // 先取消订阅
                _waveOut.Stop();
                _waveOut.Dispose();
            }
            _waveOut = null;
        }

        [RelayCommand]
        public void PlaySong()
        {
            CurrentSong = SelectedSong;
            StopSong();

            if (CurrentSong != null)
            {
                _reader = new AudioFileReader(CurrentSong.Path);
                _reader.Volume = Volume;
                _reader.CurrentTime = TimeSpan.Zero;
                _waveOut = new WaveOutEvent();
                _waveOut.Init(_reader);
                _waveOut.PlaybackStopped += _waveOut_PlaybackStopped;
                _waveOut.Play();
            }
            else
            {
                System.Windows.MessageBox.Show("未选择歌曲！", "Audio Manager - 警告");
            }
        }

        private void _waveOut_PlaybackStopped(object? sender, StoppedEventArgs e)
        {
            _reader.CurrentTime = TimeSpan.Zero;
            _waveOut.Play();
        }

        [RelayCommand]
        public void Toggle() 
        {
            if (_waveOut != null)
            {
                switch (_waveOut.PlaybackState)
                {
                    case PlaybackState.Playing:
                        _waveOut.Pause();
                        break;
                    case PlaybackState.Paused:
                        _waveOut.Play();
                        break;
                }
            }
        }

        [RelayCommand]
        public void AddSong()
        {
            // test only
            Songs.Add(new Song { Title = "音乐标题" });
        }

    }
}
