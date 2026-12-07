using AbstractControls;

public abstract class ShortcutRadioButtonGroup : CustomRadioButtonGroup
{
    public virtual void OutsideTrigger(int newI)
    {
        if (SelectedChoice > -1)
            buttons[SelectedChoice].Deselect(true);

        SelectedChoice = newI;

        if (newI > -1)
            buttons[newI].Transition();
    }
}