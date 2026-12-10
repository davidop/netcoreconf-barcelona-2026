import { computed, onBeforeUnmount, onMounted, ref, watch, type Ref } from 'vue'
import { useSlideContext } from '@slidev/client'

/**
 * Read-only projection for the demo panels (issue #22, slice 2).
 *
 * Slidev's presenter view and the projected window are separate component instances: Slidev syncs the slide,
 * not the demo state. When a presenter view is open on the same machine, the panel there publishes its state
 * on a BroadcastChannel, and the projected panel mirrors it with its controls hidden. Without a presenter view
 * (screen mirroring), nothing changes and the projected panel stays interactive.
 *
 * Same origin and same browser only; nothing leaves the laptop. This is presentation sync, not authorization:
 * the API still decides everything, and a hidden button is not an access control.
 */
const CHANNEL = 'merlinops-stage'
const HEARTBEAT_MS = 1000
/** Without a presenter heartbeat for this long, the projected panel gets its controls back. */
export const PRESENTER_TIMEOUT_MS = 3000

type Message =
  | { type: 'presenter-alive', key: string }
  | { type: 'state', key: string, state: unknown }
  | { type: 'request-state', key: string }

export function useStageSync<T>(key: string, snapshot: () => T, apply: (state: T) => void) {
  const { $renderContext } = useSlideContext()
  const role = computed(() => $renderContext.value === 'presenter' ? 'presenter'
    : $renderContext.value === 'slide' ? 'projection' : 'none')
  const lastHeartbeat = ref(0)
  const now = ref(Date.now())
  const readOnly = computed(() => role.value === 'projection' && now.value - lastHeartbeat.value < PRESENTER_TIMEOUT_MS)

  let channel: BroadcastChannel | undefined
  let timer: ReturnType<typeof setInterval> | undefined
  let stopWatch: (() => void) | undefined
  const post = (message: Message) => channel?.postMessage(message)
  // Plain JSON so Vue proxies never cross the channel.
  const publish = () => post({ type: 'state', key, state: JSON.parse(JSON.stringify(snapshot())) })

  onMounted(() => {
    if (role.value === 'none' || typeof BroadcastChannel === 'undefined') return
    channel = new BroadcastChannel(CHANNEL)
    channel.onmessage = ({ data }: MessageEvent<Message>) => {
      if (data?.key !== key) return
      if (role.value === 'presenter') {
        if (data.type === 'request-state') publish()
        return
      }
      if (data.type === 'presenter-alive' || data.type === 'state') {
        lastHeartbeat.value = Date.now()
        now.value = lastHeartbeat.value
      }
      if (data.type === 'state') apply(data.state as T)
    }
    if (role.value === 'presenter') {
      stopWatch = watch(snapshot, publish, { deep: true })
      post({ type: 'presenter-alive', key })
      publish()
      timer = setInterval(() => post({ type: 'presenter-alive', key }), HEARTBEAT_MS)
    } else {
      post({ type: 'request-state', key })
      timer = setInterval(() => { now.value = Date.now() }, HEARTBEAT_MS / 2)
    }
  })
  onBeforeUnmount(() => {
    if (timer) clearInterval(timer)
    stopWatch?.()
    channel?.close()
  })

  return { readOnly: readOnly as Readonly<Ref<boolean>> }
}
