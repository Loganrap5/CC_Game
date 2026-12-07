using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using System;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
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

    //Which button the controller lands on when each screen opens
    [Header("Controller Selection")]
    [Tooltip("Selected when the Settings screen opens (its top button or slider).")]
    public GameObject settingsFirstButton;

    [Tooltip("Selected when the Credits screen opens (usually its Back button).")]
    public GameObject creditsFirstButton;

    [Tooltip("Selected when the Controls screen opens (usually its Back button).")]
    public GameObject controlsFirstButton;

    [Tooltip("The Settings button on the main menu. Selected again when you come back from Settings.")]
    public GameObject settingsButton;

    [Tooltip("The Credits button on the main menu. Selected again when you come back from Credits.")]
    public GameObject creditsButton;

    [Tooltip("The Controls button on the Settings screen. Selected again when you come back from Controls.")]
    public GameObject controlsButton;

    //FMOD
    [Header("FMOD Buttons")]
    [SerializeField] private EventReference buttonHover;
    [SerializeField] private EventReference buttonClick;


    private void Update()
    {
        //Circle on PlayStation (B on Xbox, Escape on keyboard) goes back a screen
        if (CancelPressed())
        {
            GoBack();
        }
    }

    //Checks the UI Cancel action from the EventSystem, so it uses whatever buttons Cancel is mapped to
    private bool CancelPressed()
    {
        if (EventSystem.current == null) return false;

        InputSystemUIInputModule module = EventSystem.current.currentInputModule as InputSystemUIInputModule;

        if (module == null || module.cancel == null || module.cancel.action == null) return false;

        return module.cancel.action.WasPressedThisFrame();
    }

    //Goes back one screen depending on which one is open. Controls is checked first since it opens from Settings
    private void GoBack()
    {
        if (controlsCanvas != null && controlsCanvas.gameObject.activeSelf)
        {
            ExitControls();
        }
        else if (settingsCanvas != null && settingsCanvas.gameObject.activeSelf)
        {
            ExitSettingsMenu();
        }
        else if (creditsCanvas != null && creditsCanvas.gameObject.activeSelf)
        {
            ExitCredits();
        }

        //Already on the main menu, nothing to go back to
    }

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

        SelectButton(settingsFirstButton);
    }

    public void OpenCredits()
    {
        PlayClickSound();
        menuCanvas.gameObject.SetActive(false);
        creditsCanvas.gameObject.SetActive(true);

        SelectButton(creditsFirstButton);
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

        //Back on the Settings button so the player knows where they came from
        SelectButton(settingsButton);
    }

    public void ExitCredits()
    {
        PlayClickSound();
        menuCanvas.gameObject.SetActive(true);
        creditsCanvas.gameObject.SetActive(false);

        SelectButton(creditsButton);
    }

    public void OpenControls()
    {
        PlayClickSound();
        controlsCanvas.gameObject.SetActive(true);
        settingsCanvas.gameObject.SetActive(false);

        SelectButton(controlsFirstButton);
    }

    public void ExitControls()
    {
        PlayClickSound();
        controlsCanvas.gameObject.SetActive(false);
        settingsCanvas.gameObject.SetActive(true);

        SelectButton(controlsButton);
    }

    //Makes the controller land on this button. Needed every time a screen opens,
    //because the old selected button just got hidden and the controller would have nothing to move from.
    private void SelectButton(GameObject button)
    {
        if (button == null || EventSystem.current == null) return;

        //Clear it first so the new button properly shows as selected
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(button);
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
