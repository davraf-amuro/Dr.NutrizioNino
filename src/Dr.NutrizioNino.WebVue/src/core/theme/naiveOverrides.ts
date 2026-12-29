import type { GlobalThemeOverrides } from 'naive-ui'
import { mixColors } from '@/core/theme/color'
import type { ThemeTokens } from '@/core/theme/themeTokens'

const HOVER_MIX = 0.14
const PRESSED_MIX = 0.16
const FONT_FAMILY = 'var(--nutri-font)'
const RADIUS_CONTROL = 'var(--nutri-radius-control)'
const RADIUS_CARD = 'var(--nutri-radius-card)'

/** Traduce i token del tema attivo nelle variabili di Naive UI. */
export const buildNaiveOverrides = (t: ThemeTokens): GlobalThemeOverrides => {
  // Hover verso il testo, pressione verso il fondo: vale in entrambi i temi
  const states = (color: string) => ({
    hover: mixColors(color, t.ink, HOVER_MIX),
    pressed: mixColors(color, t.bg, PRESSED_MIX)
  })
  const primary = states(t.federal)
  const info = states(t.info)
  const success = states(t.ok)
  const warning = states(t.caution)
  const error = states(t.alert)
  const controlBorder = `1px solid ${t.controlBorder}`

  return {
    common: {
      fontFamily: FONT_FAMILY,
      borderRadius: RADIUS_CONTROL,
      borderRadiusSmall: '6px',
      baseColor: t.onFederal,
      primaryColor: t.federal,
      primaryColorHover: primary.hover,
      primaryColorPressed: primary.pressed,
      primaryColorSuppl: t.federal,
      infoColor: t.info,
      infoColorHover: info.hover,
      infoColorPressed: info.pressed,
      infoColorSuppl: t.info,
      successColor: t.ok,
      successColorHover: success.hover,
      successColorPressed: success.pressed,
      successColorSuppl: t.ok,
      warningColor: t.caution,
      warningColorHover: warning.hover,
      warningColorPressed: warning.pressed,
      warningColorSuppl: t.caution,
      errorColor: t.alert,
      errorColorHover: error.hover,
      errorColorPressed: error.pressed,
      errorColorSuppl: t.alert,
      textColorBase: t.ink,
      textColor1: t.ink,
      textColor2: t.ink,
      textColor3: t.inkMuted,
      placeholderColor: t.inkMuted,
      iconColor: t.inkMuted,
      bodyColor: t.bg,
      cardColor: t.surface,
      modalColor: t.surface,
      popoverColor: t.surface,
      tableColor: t.surface,
      tableHeaderColor: t.panel,
      inputColor: t.panel,
      actionColor: t.panel,
      hoverColor: t.hover,
      borderColor: t.panelLine,
      dividerColor: t.panelLine
    },
    Card: { borderRadius: RADIUS_CARD, paddingSmall: '10px 12px', paddingMedium: '12px 14px', paddingLarge: '14px 16px', titleFontSizeSmall: '16px', titleFontSizeMedium: '17px', titleFontSizeLarge: '18px', titleFontWeight: '600' },
    DataTable: { borderRadius: RADIUS_CARD, thColor: t.panel, tdColorHover: t.hover, thFontWeight: '600' },
    Table: { borderRadius: RADIUS_CARD, thColor: t.panel, tdColorStriped: t.panel, thFontWeight: '600' },
    Input: { border: controlBorder, color: t.panel, colorFocus: t.panel },
    InternalSelection: { border: controlBorder, color: t.panel, colorActive: t.panel },
    Checkbox: { border: controlBorder },
    Radio: { buttonBorderColor: t.controlBorder, buttonColor: t.panel },
    Button: { border: controlBorder },
    Progress: { railColor: t.panelLine },
    Menu: { borderRadius: RADIUS_CONTROL, itemTextColor: t.inkMuted, itemIconColor: t.inkMuted, itemHeight: '38px' },
    Steps: {
      headerTextColorFinish: t.ink,
      headerTextColorProcess: t.ink,
      headerTextColorWait: t.inkMuted,
      descriptionTextColorFinish: t.inkMuted,
      descriptionTextColorProcess: t.inkMuted,
      descriptionTextColorWait: t.inkMuted
    },
    Drawer: { color: t.panel }
  }
}
