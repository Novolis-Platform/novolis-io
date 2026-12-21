using Novolis.IO.ConnectedDevices;

namespace Novolis.IO.Unit;

public sealed class ConnectedDevicesTests
{
    [Test]
    public async Task Filter_matches_hardware_and_text_criteria()
    {
        var descriptor = CreateDescriptor();
        var filter = new ConnectedDeviceFilter
        {
            VendorId = 0x1234,
            ProductId = 0x5678,
            SerialNumber = "knob-01",
            ProductNameContains = "control",
            ManufacturerContains = "example",
            FriendlyNameContains = "macro",
        };

        await Assert.That(filter.Matches(descriptor)).IsTrue();
    }

    [Test]
    public async Task Filter_rejects_a_different_interface()
    {
        var descriptor = CreateDescriptor();
        var filter = new ConnectedDeviceFilter
        {
            VendorId = 0x1234,
            ProductId = 0x9999,
        };

        await Assert.That(filter.Matches(descriptor)).IsFalse();
    }

    [Test]
    public async Task Descriptor_formats_vendor_and_product_identifier()
    {
        await Assert.That(CreateDescriptor().HardwareId).IsEqualTo("1234:5678");
    }

    [Test]
    public async Task Catalog_enumerates_current_hid_interfaces()
    {
        using var catalog = new ConnectedDeviceCatalog();
        var devices = catalog.EnumerateHidDevices();

        foreach (var device in devices)
        {
            Console.WriteLine(
                $"HID {device.Descriptor.HardwareId} " +
                $"{device.Descriptor.FriendlyName} " +
                $"path={device.Descriptor.DevicePath}");
        }

        await Assert.That(devices).IsNotNull();
    }

    [Test]
    public async Task Macro_pad_action_round_trips_its_four_byte_record()
    {
        var action = WebHubMacroPadAction.Keyboard(0x02, 0x04);
        var copy = WebHubMacroPadAction.FromBytes(action.ToByteArray());

        await Assert.That(copy).IsEqualTo(action);
        await Assert.That(copy.ToString()).Contains("Keyboard");
    }

    [Test]
    public async Task Macro_pad_media_action_has_a_friendly_description()
    {
        var action = WebHubMacroPadAction.Media(0x00E9);

        await Assert.That(action.Description).IsEqualTo("Media: Volume up");
        await Assert.That(
            WebHubMacroPadActionDescriptions.DescribeParameters(action))
            .Contains("consumerUsage=0x00E9");
    }

    [Test]
    public async Task Useful_knob_preset_fixes_volume_direction_and_mute_press()
    {
        var actions = WebHubMacroPadPresets.CreateUsefulKnobActions();

        await Assert.That(actions.Count).IsEqualTo(9);
        await Assert.That(actions[0].Description).IsEqualTo("Media: Play / pause");
        await Assert.That(actions[1].Description).IsEqualTo("Media: Volume up");
        await Assert.That(actions[2].Description).IsEqualTo("Media: Volume down");
        await Assert.That(actions[6].Description).Contains("Alt + Tab");
    }

    [Test]
    public async Task Macro_pad_target_uses_the_full_size_4x4_hardware_id()
    {
        var filter = new ConnectedDeviceFilter
        {
            VendorId = WebHubMacroPad.VendorId,
            ProductId = WebHubMacroPad.ProductId,
        };
        var usages = new List<uint> { WebHubMacroPad.ConfigurationUsage };

        await Assert.That(filter.VendorId).IsEqualTo(0x6D7D);
        await Assert.That(filter.ProductId).IsEqualTo(0xDCFC);
        await Assert.That(usages).Contains(0xFF000001u);
    }

    [Test]
    public async Task Factory_keytron_action_round_trips_three_bytes()
    {
        var action = KeytronLegacyAction.Keyboard(0x03, 0x2B);
        var copy = KeytronLegacyAction.FromBytes(action.ToByteArray());

        await Assert.That(copy).IsEqualTo(action);
        await Assert.That(copy.Description).Contains("Ctrl + Shift + Tab");
    }

    [Test]
    public async Task Factory_keytron_action_bytes_have_meaningful_names()
    {
        var action = KeytronLegacyAction.Consumer(0x00E9);

        await Assert.That(KeytronLegacyActionDescriptions.DescribeType(action.Type))
            .Contains("Consumer/media control");
        await Assert.That(KeytronLegacyActionDescriptions.DescribeParameters(action))
            .Contains("consumerUsage=0x00E9");
    }

    [Test]
    public async Task Factory_keytron_preset_has_safe_test_slots()
    {
        var actions = KeytronLegacyPresets.CreateUsefulMap();

        await Assert.That(actions.Count).IsEqualTo(25);
        await Assert.That(actions[11].Description).IsEqualTo("Keyboard: F24");
        await Assert.That(actions[12].Description).IsEqualTo("Media: Play / pause");
        await Assert.That(actions[15].Description).IsEqualTo("Media: Mute");
        await Assert.That(actions[16].Description).IsEqualTo("Media: Play / pause");
        await Assert.That(actions[17].Description).IsEqualTo("Media: Volume down");
        await Assert.That(actions[18].Description).IsEqualTo("Media: Volume up");
        await Assert.That(actions[22].Description).IsEqualTo("Media: Mute");
        await Assert.That(actions.Select(
            (action, index) =>
                index < 12
                    ? action.Type == KeytronLegacyActionType.Keyboard
                    : action.Type == KeytronLegacyActionType.Consumer)
            .All(isExpectedType => isExpectedType)).IsTrue();
    }

    [Test]
    public async Task Factory_keytron_everyday_map_types_ordinary_keys()
    {
        var actions = KeytronLegacyPresets.CreateEverydayMap();

        await Assert.That(actions.Count).IsEqualTo(25);
        await Assert.That(actions[0].Description).IsEqualTo("Keyboard: 7");
        await Assert.That(actions[3].Description).IsEqualTo("Keyboard: /");
        await Assert.That(actions[11].Description).IsEqualTo("Keyboard: Shift + =");
        await Assert.That(actions[14].Description).IsEqualTo("Keyboard: Enter");
        await Assert.That(actions[15].Description).IsEqualTo("Keyboard: Backspace");
        await Assert.That(actions[16].Description).IsEqualTo("Media: Play / pause");
        await Assert.That(actions.Take(16).All(
            action => action.Type == KeytronLegacyActionType.Keyboard)).IsTrue();
        await Assert.That(actions.Skip(16).All(
            action => action.Type == KeytronLegacyActionType.Consumer)).IsTrue();
    }

    [Test]
    public async Task Factory_keytron_lighting_settings_preserve_rgb_color()
    {
        var settings = KeytronLegacyLightingSettings.FromRgb(0xFF, 0x00, 0x00);
        var copy = settings.ToRgb();

        await Assert.That(settings.ToCommandSettings().Length).IsEqualTo(13);
        await Assert.That(copy.Red).IsEqualTo((byte)0xFF);
        await Assert.That(copy.Green).IsEqualTo((byte)0x00);
        await Assert.That(copy.Blue).IsEqualTo((byte)0x00);
        await Assert.That(settings.EffectMode).IsEqualTo(settings.Mode);
        await Assert.That(settings.MasterBrightness).IsEqualTo(settings.Brightness);
        await Assert.That(settings.AnimationSpeed).IsEqualTo(settings.Speed);
        await Assert.That(settings.UseCustomColor).IsEqualTo(settings.Custom);
    }

    [Test]
    public async Task Factory_fei_ma_led_map_color_round_trips_rgb()
    {
        var color = KeytronLegacyLedColor.FromBytes([0x00, 0xFF, 0x00]);

        await Assert.That(color).IsEqualTo(KeytronLegacyLedColor.DefaultGreen);
        await Assert.That(color.ToByteArray()).IsEquivalentTo(new byte[] { 0x00, 0xFF, 0x00 });
    }

    [Test]
    public async Task Factory_fei_ma_lighting_effect_parses_live_command_03()
    {
        var parsed = KeytronLegacyLedEffect.TryParse(
            [0x03, 0x00, 0x0A, 0x04, 0x02, 0x00, 0x00, 0x00, 0xFF, 0x00, 0xFF, 0x00, 0xFF],
            out var effect);

        await Assert.That(parsed).IsTrue();
        await Assert.That(effect.Mode).IsEqualTo((byte)KeytronLegacyLedEffectMode.Custom);
        await Assert.That(effect.Hue).IsEqualTo((ushort)0x00FF);
        await Assert.That(effect.Saturation).IsEqualTo((ushort)0x00FF);
        await Assert.That(effect.Value).IsEqualTo((ushort)0x00FF);
        await Assert.That(effect.Color.Red).IsEqualTo((byte)0xFF);
        await Assert.That(effect.ToLightingSettings().Hue).IsEqualTo((byte)0xFF);
        await Assert.That(effect.ToRecordBytes()).IsEquivalentTo(
            new byte[] { 0x04, 0x02, 0x00, 0x00, 0x00, 0xFF, 0x00, 0xFF, 0x00, 0xFF });
        await Assert.That(effect.ToLightingSettings().MasterBrightness).IsEqualTo((byte)0x02);
    }

    [Test]
    public async Task Factory_fei_ma_lighting_write_encodes_blue_as_hsv_words()
    {
        var settings = KeytronLegacyLightingSettings.FromRgb(0x00, 0x00, 0xFF);
        var effect = new KeytronLegacyLedEffect(
            0,
            (byte)KeytronLegacyLedEffectMode.Custom,
            0x05,
            0x00,
            KeytronLegacyLedEffect.CustomColorFlag,
            settings.Hue,
            settings.Saturation,
            settings.Value);

        await Assert.That(settings.Hue).IsEqualTo((byte)170);
        await Assert.That(effect.ToRecordBytes()).IsEquivalentTo(
            new byte[] { 0x04, 0x05, 0x00, 0x02, 0x00, 0xAA, 0x00, 0xFF, 0x00, 0xFF });
        await Assert.That(effect.ToLightingSettings().UseCustomColor).IsTrue();
        var alwaysOnBlue = KeytronLegacyLightingSettings.FromRgb(
            0x00,
            0x00,
            0xFF,
            (byte)KeytronLegacyLedEffectMode.AlwaysOn,
            0x05,
            0);
        await Assert.That(alwaysOnBlue.Mode).IsEqualTo((byte)KeytronLegacyLedEffectMode.AlwaysOn);
        await Assert.That(alwaysOnBlue.Hue).IsEqualTo((byte)170);
    }

    [Test]
    public async Task Factory_fei_ma_rgb_bytes_in_hsv_slots_decode_as_fault_red()
    {
        var parsed = KeytronLegacyLedEffect.TryParse(
            [0x03, 0x00, 0x0A, 0x04, 0x6F, 0x5F, 0x01, 0x00, 0x00, 0xFF, 0xFF, 0x00, 0xFF],
            out var effect);

        await Assert.That(parsed).IsTrue();
        await Assert.That(effect.Hue).IsEqualTo((ushort)0x0000);
        await Assert.That(effect.Saturation).IsEqualTo((ushort)0xFFFF);
        await Assert.That(effect.Value).IsEqualTo((ushort)0x00FF);
        await Assert.That(effect.Color.Red).IsEqualTo((byte)0xFF);
    }

    [Test]
    public async Task Factory_fei_ma_macro_table_packs_press_and_release_events()
    {
        var table = KeytronLegacyMacroTable.Pack(
        [
            [
                new KeytronLegacyMacroEvent(0, 0x04, 20),
                new KeytronLegacyMacroEvent(1, 0x04, 10),
            ],
        ]);

        await Assert.That(table.Macros[0].Events.Count).IsEqualTo(2);
        await Assert.That(table.ToIndexBytes()[2]).IsEqualTo((byte)2);
        await Assert.That(KeytronLegacyAction.Macro(0).Description).Contains("Macro slot 0");
        await Assert.That(KeytronLegacyMacroEvent.FromBytes(table.ToUnitBytes().AsSpan(0, 4)).Usage)
            .IsEqualTo((byte)0x04);
    }

    private static ConnectedDeviceDescriptor CreateDescriptor() =>
        new()
        {
            DevicePath = "hid-test-path",
            VendorId = 0x1234,
            ProductId = 0x5678,
            SerialNumber = "knob-01",
            Manufacturer = "Example Controls",
            ProductName = "Control Keyboard",
            FriendlyName = "Example Macro Keyboard",
        };
}
