using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using System;
using UnityEngine.SceneManagement;
using FMODUnity;
using FMOD.Studio;

public class MainMenu : MonoBehaviour
{
    //Canvases
    [Header("Canvases")]
    public Canvas menuCanvas;
    public Canvas settingsCanvas;
    public Canvas creditsCanvas;
    public Canvas controlsCanvas;

    //FMOD
    [Header("FMOD Buttons")]
    [SerializeField] private EventReference buttonHover;
    [SerializeField] private EventReference buttonClick;


    public void StartGame()    //Name is very specific be sure it matches
    {
        PlayClickSound();
        SceneManager.LoadScene("Main Scene BACKUP");
    }

    public void OpenSettingsMenu()
    {
        PlayClickSound();
        menuCanvas.gameObject.SetActive(false);
        settingsCanvas.gameObject.SetActive(true);
    }

    public void OpenCredits()
    {
        PlayClickSound();
        menuCanvas.gameObject.SetActive(false);
        creditsCanvas.gameObject.SetActive(true);
    }

    public void ExitGame()
    {
        PlayClickSound();

#if UNITY_EDITOR
        //Editor code has to be wrapped like this or the build wont work
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
        
    }

    public void ExitSettingsMenu()
    {
        PlayClickSound();
        menuCanvas.gameObject.SetActive(true);
        settingsCanvas.gameObject.SetActive(false);
    }

    public void ExitCredits()
    {
        PlayClickSound();
        menuCanvas.gameObject.SetActive(true);
        creditsCanvas.gameObject.SetActive(false);
    }

    public void OpenControls()
    {
        PlayClickSound();
        controlsCanvas.gameObject.SetActive(true);
        settingsCanvas.gameObject.SetActive(false);
    }

    public void ExitControls()
    {
        PlayClickSound();
        controlsCanvas.gameObject.SetActive(false);
        settingsCanvas.gameObject.SetActive(true);
    }

    public void PlayHoverSound()
    {
        RuntimeManager.PlayOneShot(buttonHover);
    }

    public void PlayClickSound()
    {
        RuntimeManager.PlayOneShot(buttonClick);
    }
}
