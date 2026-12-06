import { isNewerVersion } from '../logic/modBridge.ts'
import { useI18n } from '../i18n/index.ts'
import { useAppState } from '../state/context.ts'

const UPDATE_GUIDE = 'https://github.com/Brombeerstrauss/vampire-survivors-cheatsheet/blob/main/mod/README.md#installation'

/**
 * Says that a newer mod is out when the connected one is older than the version in this build of
 * the app. Needs no request of its own: the app knows the newest version from its build.
 */
export function ModUpdateNotice({ className = '' }: { className?: string }) {
  const { live } = useAppState()
  const { t } = useI18n()
  if (!live.plugin || !__MOD_VERSION__ || !isNewerVersion(__MOD_VERSION__, live.plugin)) return null
  return (
    <p className={`rounded-xl border border-gold-500/40 bg-gold-500/10 px-3 py-2 text-sm text-white/85 ${className}`}>
      {t.modUpdate(__MOD_VERSION__, live.plugin)}{' '}
      <a className="text-gold-300 underline" href={UPDATE_GUIDE} target="_blank" rel="noreferrer">
        {t.modUpdateHow}
      </a>
    </p>
  )
}
