using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GITC.Core
{
    public enum SpriteStates
    {
        idle,
        moveleft,
        moveright,
        //Deprecated: BestTea top-down/combat states, not used by the FAV side-scroller
        //moveup,
        //movedown,
        jump,
        //attack,
        //drinktea,
        //specialattack,
        interact,
        hide
    }

    // Animation names in Content/Data/animations/*.json, Name_Direction (E = facing right, W = facing left)
    public enum SpriteAnimations
    {
        Idle_E,
        Idle_W,
        Run_E,
        Run_W,
        Jump_E,
        Jump_W,
        Hide_E,
        Hide_W,
        Dead_E,
        Dead_W
    }

    public enum SpriteType
    {
        player,
        dummytest
    }

    public enum GameStates
    {
        settings,
        inventory,
        play,
        mainmenu,
        interact,
        overworld,
        scene,
        pause
    }

    public enum BSettings
    {
        fullscreen,
        v_sync,
        // Show the operating system's pointer instead of the in-game one
        system_cursor,
        // The CRT shader as a whole (off = plain picture, for slow machines)
        crt
    }

    // Short bursts of the CRT shader when something happens in a mission
    public enum ScreenEffects
    {
        red_pulse,
        static_burst,
        glitch
    }

    public enum ISettings
    {
        resolution_x,
        resolution_y,
        // 0-100
        volume_master,
        volume_music,
        volume_sfx,
        crt_scanlines,
        crt_curvature,
        crt_glow,
        crt_vignette,
        crt_noise,
        // Strength of the ScreenEffects bursts
        crt_events
    }

    public enum UserStats
    {
        health,
        max_health,
        operator_points,
        max_operator_points,
        speed,
        jump_height
        //Deprecated: BestTea stats, not used by GITC
        //tea,
        //max_tea,
        //damage,
        //armor,
        //attack_speed,
        //attack_range
    }

    public enum UserMovement
    {
        velocity_x,
        max_velocity_x,
        velocity_y,
        max_velocity_y,
        acceleration_x,
        acceleration_y
    }

    public enum KeyBinds
    {
        fav_left,
        fav_right,
        fav_hide,
        fav_jump,
        lvm_up,
        lvm_down,
        lvm_left,
        lvm_right,
        focus_tim,
        focus_fav,
        focus_lvm,
        focus_vm,
        settings,
        confirm,
        him_up_left,
        him_up_right,
        him_down_left,
        him_down_right,
        him_replay
        //Deprecated: BestTea keybinds, replaced by the module-specific binds above
        //moveleft,
        //moveright,
        //moveup,
        //movedown,
        //jump,
        //attack,
        //drinktea,
        //specialattack,
        //interact,
        //inventory,
        //map
    }

    public enum WeirdKeys
    {
        leftclick = 255,
        rightclick,
        scroll_up,
        scroll_down
    }

    public enum Commands
    {
        changedir = 0,
        listdir,
        echo,
        whispers,
        help,
        clear,
        read,
        whoami
    }

    // Matches the "id" values in Content/Data/companies.json
    public enum Companies
    {
        swiftail,
        priden,
        slithiss,
        wisdus,
        wisdus_prior,
        highmount_prior,
        deepward,
        whiteout
    }

    public enum ModuleTypes
    {
        tim,
        fav,
        lvm,
        vm,
        him,
        pm
    }

    // Messages passed between modules through ModuleManager (see ModuleEvent)
    public enum ModuleEventTypes
    {
        op_penalty,
        op_gain,
        command_required,
        command_satisfied,
        command_failed,
        agent_died,
        agent_revived,
        him_started,
        him_ended,
        maze_failed,
        maze_required,
        maze_completed,
        vital_critical,
        vital_nudge,
        time_expired,
        // A vital's natural change per second is set (amount in hundredths of a unit, tag = vital name)
        vital_drift,
        // A line for the console (tag = text)
        tim_message
    }

    // The four buttons of the HIM dial, in reading order (the art is split into quarters)
    public enum HimQuadrants
    {
        up_left,
        up_right,
        down_left,
        down_right
    }

    // Where a HIM puzzle is: showing the sequence, waiting for the player, or finished
    public enum HimPhases
    {
        playback,
        input,
        success,
        failed
    }

    // The three ways through the story; revelation only opens once the other two are completed (SaveManager.IsPathOpen)
    public enum StoryPaths
    {
        genesis,
        lamentation,
        revelation
    }

    public enum MissionStatus
    {
        running,
        won,
        lost
    }

    // The field agent's vital signs (VitalsModel keeps them in a list indexed by this enum)
    public enum Vitals
    {
        heart_rate,
        sanity,
        temperature
    }

    public enum VitalStates
    {
        normal,
        warning,
        critical
    }
}
