import Box from '@mui/material/Box'
import Typography from '@mui/material/Typography'

/** youtube-nocookie.com: YouTube не ставить cookie, доки користувач не натисне «відтворити». */
export function VideoEmbed({ videoId, title }: { videoId: string; title: string }) {
  return (
    <Box component="section" sx={{ displayPrint: 'none' }}>
      <Typography variant="h5" component="h2" gutterBottom>
        Відео
      </Typography>
      <Box
        component="iframe"
        src={`https://www.youtube-nocookie.com/embed/${videoId}`}
        title={`Відео: ${title}`}
        loading="lazy"
        allow="accelerometer; encrypted-media; gyroscope; picture-in-picture; fullscreen"
        referrerPolicy="strict-origin-when-cross-origin"
        sx={{ display: 'block', width: '100%', aspectRatio: '16 / 9', border: 0, borderRadius: 1 }}
      />
    </Box>
  )
}
